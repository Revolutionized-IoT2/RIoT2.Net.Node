# RIoT2.Net.Node

ASP.NET Core .NET 10 device host for the [RIoT2](https://github.com/Revolutionized-IoT2)
platform. It loads device plugin assemblies, connects to the MQTT broker through
`RIoT2.Core`, applies orchestrator-supplied device configuration, and exposes the node HTTP
endpoints consumed by the orchestrator.

- Type: ASP.NET Core web application
- Target framework: `net10.0`
- Core packages: `RIoT2.Core.Node` and `RIoT2.Core.Hosting` 2.0.0 (version in `Directory.Packages.props`)
- Container image: `ghcr.io/revolutionized-iot2/riot2-node`

How the node fits into the platform: [architecture overview](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/architecture/overview.md).

## Contents

| Path | Contents |
|---|---|
| `Program.cs` | Service registration, plugin loading, configuration application and HTTP endpoints |
| `Services/` | Settings (`NodeOptions`), node configuration, MQTT hosted service and configuration coordination |
| `PluginLoader.cs`, `PluginLoadContext.cs` | Runtime plugin loading; shares the assemblies in Core's `PluginHostContract` |
| `Plugins/` | Plugin assemblies copied beside the executable for local/dev runs |
| `Data/` | Runtime manifests, the saved configuration (`configuration.applied.json`), the plugin install journal and refused package, the documents devices write (`documents/`), and development-only local configuration |
| `Tests/` | Hardware-free MSTest integration and unit tests |
| `Dockerfile`, `Dockerfile_Arm64` | amd64 and arm64 production images |

## Runtime behaviour

At startup the node:

1. Validates `RIOT2_NODE_ID`, `RIOT2_NODE_URL` and `RIOT2_MQTT_IP`.
2. Installs a staged plugin package: the contents of `Plugins/` move to `Plugins.previous/`, those
   of `Plugins.new/` to `Plugins/`.
3. Loads plugin assemblies from `Plugins/`, discovers `IDevicePlugin`, lets the plugin register its
   services and devices, and adds the plugin's controllers. If a package installed at this start
   doesn't load, the node puts the previous plugins back and exits with code 75, once; the
   container restarts it with them. (A first install has nothing to go back to and stays.)
4. Applies the configuration it saved last (`Data/configuration.applied.json` under the content
   root, `/app/Data` in the image), so its devices run even while the orchestrator is down.
5. Starts MQTT and the scheduler, publishes its configuration status and its presence (both
   retained) and applies the device configuration from the orchestrator.

The orchestrator sends a configuration command on startup, on each MQTT reconnect, after an
orchestrator restart and after a save in the UI. From Orchestrator 1.5.0 it carries the
configuration's `hash`: when the node already runs it with every device running, the node only
publishes its status, without downloading anything. Otherwise the node downloads the configuration
and restarts only the devices whose entry was added, changed or removed, plus configured devices
that are not running; an unchanged configuration leaves every device and its in-flight commands
alone, and the log says `Device configuration unchanged`. If the download fails, the node keeps
its configuration and reports `failed`. The status (`riot2/node/{id}/status`: `applying`,
`applied` with the devices that aren't running, `failed`, `pendingRestart`) feeds the sync state
that the orchestrator reports in `GET /api/nodes`.

Commands that carry a `correlationId` (from Orchestrator 1.4.0) are answered on
`riot2/node/{id}/command/result` with `executed`, `failed`, `unknownCommand`, `rejected` or
`duplicate` (executed before); a redelivered command runs only once. A command that arrives while its device or the
configuration isn't ready yet is answered `rejected`, and the orchestrator sends it again.

Before each configuration is applied, the node checks its `pluginPackageUrl`
([design 7.2](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/design/desired-state-configuration.md) phase 4): it reads `<url>.sha256`
and compares it with the installed manifest's `sha256` (the file name without a sidecar).
A changed package is downloaded, its hash verified, extracted into `Plugins.new/` and checked
for `coreVersion` (same Core major, minor no newer than the node's); the node saves the
configuration, reports `pendingRestart` and restarts. A refused package (hash mismatch,
incompatible, not loadable) leaves `Plugins/` alone: the devices run with the installed plugins
and the status is `failed` with the reason. A package refused for good is not downloaded again;
delete `Data/plugins.rejected.json` to retry it.

If no plugin assembly loads, the node logs `NO PLUGINS LOADED` and continues to serve its node
endpoints. Device functionality is unavailable until a plugin package is installed and the node
restarts.

The node participates in these platform contracts:

- [Node configuration, templates and plugins](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/configuration.md)
- [MQTT topics and payloads](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/mqtt-topics.md)
- [HTTP and gRPC APIs](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/http-api.md)
- [Environment variables, ports, volumes and images](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/env-vars.md)

## Configuration

The production node is configured with environment variables, read once at startup by
`Services/NodeOptions.cs`. Startup fails with one message that lists every missing or invalid
setting:

| Variable | Required | Purpose |
|---|---|---|
| `RIOT2_NODE_ID` | Yes | Node id and MQTT client id; must match the orchestrator node configuration |
| `RIOT2_NODE_URL` | Yes | Absolute `http://` or `https://` base URL advertised to the orchestrator |
| `RIOT2_MQTT_IP` | Yes | MQTT broker host name or IP |
| `RIOT2_MQTT_PORT` | No | MQTT broker port; default 1883 |
| `RIOT2_MQTT_USERNAME` | No | MQTT username |
| `RIOT2_MQTT_PASSWORD` | No | MQTT password |
| `RIOT2_MQTT_TLS`, `RIOT2_MQTT_CA_FILE` | No | TLS to the broker (port 8883), optionally with a private CA (Node 1.13.0) |
| `RIOT2_SECURITY_MODE`, `RIOT2_API_KEY`, … | No | The optional security mode; only `off` yet. The key is sent when the node fetches its configuration ([env-vars](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/env-vars.md#shared-variables)) |
| `RIOT2_LOG_FORMAT` | No | `text` (default) or `json` for the console and `Logs/RIoT2.log` |
| `RIOT2_LOG_LEVEL` | No | `Trace` … `Critical`; default `Information` |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | No | OTLP collector for metrics, such as `http://otel-collector:4317`; unset exports nothing |
| `RIOT2_TRACING` | No | `true` also exports traces; needs the endpoint |

Logs go to the console and to `Logs/RIoT2.log` (`/app/Logs`), rolled daily and at 50 MB, 14 files
kept, through `AddRIoT2Logging()` from `RIoT2.Core.Hosting`. While a command runs, every line,
including the device's own, ends with `[CorrelationId=…]`.

Metrics go out through `AddRIoT2Telemetry()` when the endpoint is set: `riot2.node.*` (devices by
state, device restarts, commands, reports, configuration applies), `riot2.mqtt.*`, ASP.NET Core and
the runtime, with the node id as `service.instance.id`. Every name is in the
[metrics contract](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/metrics.md).

Debug builds are special: they load `Data/local.configuration.json` and ignore the normal MQTT
configuration message path. That file can hold real credentials. Use Release for integration tests,
screenshots and real-device runs.

## Build and test

From the workspace root (`C:\Src\RIoT2`):

```powershell
dotnet build .\RIoT2.Net.Node\RIoT2.Net.Node.csproj
dotnet test .\RIoT2.Net.Node\Tests\RIoT2.Net.Node.Tests.csproj -c Release
```

The tests use a loopback MQTT broker, an HTTP configuration endpoint and simulated device
transports, and install the Devices plugin zip from the build. They do not execute the Docker image, download from a release URL,
talk to an external orchestrator, or contact physical hardware.

The [end-to-end tests](https://github.com/Revolutionized-IoT2/RIoT2.Tests/blob/main/README.md#end-to-end-tests) in RIoT2.Tests run this `Program`, with the Devices plugin in
`Plugins\`, against the Orchestrator and a broker. They run on every RIoT2.Tests push and
nightly against `main`.

To try an unreleased Core, pack it into `C:\Src\RIoT2\.localfeed` and restore with that folder as
an extra source. A local package is not a published release.

## Run locally

Use a Release build and a test broker/orchestrator:

```powershell
$env:RIOT2_NODE_ID = "<node-guid>"
$env:RIOT2_NODE_URL = "http://<node-host>"
$env:RIOT2_MQTT_IP = "<broker-host>"
$env:RIOT2_MQTT_USERNAME = "<mqtt-user>"
$env:RIOT2_MQTT_PASSWORD = "<mqtt-password>"
dotnet run --project .\RIoT2.Net.Node\RIoT2.Net.Node.csproj -c Release
```

Put plugin assemblies in the publish/runtime `Plugins/` folder, or set `pluginPackageUrl` in the
node's configuration and the node installs the package itself.

## Docker

Build from this repository root. The GitHub Packages token is passed as a BuildKit secret, so it
never lands in an image layer:

```powershell
$env:NUGET_AUTH_TOKEN = '<github-packages-token>'
docker build --secret id=nuget_token,env=NUGET_AUTH_TOKEN -t riot2-net-node .
```

The default Dockerfile uses `aspnet:10.0-alpine` and `sdk:10.0-alpine`. `Dockerfile_Arm64` uses
`aspnet:10.0-noble-arm64v8` for runtime and builds on the amd64 `sdk:10.0` image.

Run with mounted runtime folders:

```powershell
docker run -d --name riot2-net-node -p 80:80 `
  -e RIOT2_NODE_ID=<node-guid> `
  -e RIOT2_NODE_URL=http://<node-host> `
  -e RIOT2_MQTT_IP=<broker-host> `
  -e RIOT2_MQTT_USERNAME=<mqtt-user> `
  -e RIOT2_MQTT_PASSWORD=<mqtt-password> `
  -v C:\path\to\data:/app/Data `
  -v C:\path\to\logs:/app/Logs `
  -v C:\path\to\plugins:/app/Plugins `
  riot2-net-node
```

The image listens on container port 80 and has no `USER` directive, so it runs as root. The
published image does not declare volumes; mount `/app/Data`, `/app/Logs` and `/app/Plugins`
yourself. Its `HEALTHCHECK` calls `/health`, so `docker ps` shows the node as unhealthy while
it has no broker connection. To run the node together with the rest of the stack, use the
compose file in [deploy/](https://github.com/Revolutionized-IoT2/.github/tree/main/deploy)
(`--profile node`, or `compose.node-raspi.yml` on a Raspberry Pi).

## HTTP endpoints

Node endpoints are documented in the hub [HTTP contract](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/http-api.md).
This repository currently serves:

| Method | Route | Purpose |
|---|---|---|
| `GET` | `/api/node/manifest` | Node manifest from `Data/Manifest.json` |
| `GET` | `/api/node/plugin/manifest` | Loaded plugin package manifest |
| `GET` | `/api/device/status` | States for devices whose state is known; `authorization` for a device that signs in to an account |
| `GET` | `/api/device/configuration/templates` | Configuration templates, parameter definitions (Node 1.11.0) and Matter endpoint declarations from loaded devices |
| `POST` | `/api/device/{id}/authorization/start` | Starts a device's account sign-in: `{ redirectUri, state }` → `{ authorizeUrl }` |
| `POST` | `/api/device/{id}/authorization/complete` | Completes it with the provider's code: `{ code, redirectUri }` |
| `GET` | `/api/node/documents` | Files devices wrote into `Data/documents`, such as the EV charging cost report (Core 2.5.0) |
| `GET` | `/api/node/documents/{name}` | Downloads one; a name that isn't a plain document name is `400` |
| `GET` | `/health` | ASP.NET Core health check |

Loaded plugin controllers can add their own routes, such as the default devices plugin's
`POST /api/webhook/{address}` and download endpoints. Every route has a policy for the optional
security mode ([design 7.5](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/design/security-mode.md)): the node's are `Viewer`, except the sign-in routes (`Admin`), and a plugin action without one gets `Viewer`
(`GET`) or `Operator`. While `RIOT2_SECURITY_MODE` is `off`, every request passes.

## Versions and releases

- Release notes are in [CHANGELOG.md](CHANGELOG.md).
- Push a tag `x.y.z` to release. The release workflow runs the tests, then publishes the amd64
  and arm64 images. Every push runs the same checks and both image builds in CI
  ([CI guide](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/guides/ci.md)).
- Update the Node image before installing `net10.0` plugin zips. A `net10.0` plugin cannot load
  into a `net9.0` node, while the compatibility tests prove a `net9.0` plugin can load into the
  `net10.0` node.
- Release the Node image and the plugin packages together, node first. Plugins run with the Node
  host's `RIoT2.Core*` assemblies: a plugin built against a newer Core than the node's doesn't
  load, and since 1.14.0 the node refuses to install it. Node 2.0.0 runs on Core 2.0.0 and refuses
  plugins built on Core 1.x (another major): install Devices and RasPi.Devices 2.0.0 with it.
  Plugins built before the 1.13.0 package split need the `RIoT2.Core` facade, which is gone.

## Contributing

- Instructions for AI coding agents: [AGENTS.md](AGENTS.md).
- Platform documentation: [.github/docs](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/README.md).

## License

See [LICENSE](LICENSE).
