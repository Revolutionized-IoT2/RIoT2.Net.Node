# Changelog

All notable changes to `RIoT2.Net.Node`. A version is released by pushing a git tag; CI then
publishes Docker images to GitHub Container Registry.

## [Unreleased]

## [2.5.1] - 2026-12-08

- Fixed: updated to `RIoT2.Core.*` 2.5.1, which overrides `ReadAsPropertyName` and `WriteAsPropertyName` on
  `LenientStringConverter`. Loading a saved or downloaded node configuration with `ValueSchema.Properties` (such as a
  forecast schema) threw `NotSupportedException`. Existing plugins built on Core 2.5.0 continue to work unchanged.

## [2.5.0] - 2026-12-01

The node's documents folder, for the EV charging cost report
([I64](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-4b.md#i64-ev-charging-cost-ledger-and-report-m)).
Plugins built on RIoT2.Core 2.5.0 (RIoT2.Net.Devices 2.3.0) need this node.

- Changed: built on `RIoT2.Core.Node`, `RIoT2.Core.Hosting` and `RIoT2.Core.Devices` 2.5.0.
- Added: the documents folder (`Data/documents`, on the `node-data` volume): `GET /api/node/documents` lists its files
  (`NodeDocument`: `name`, `size`, `modified`, `contentType`, newest first) and `GET /api/node/documents/{name}`
  downloads one, `Viewer` policy. Devices write reports there. A name is a plain file name (`NodeDocuments.IsValidName`):
  anything else is `400`, a missing file `404`. Tests: `DocumentEndpointTests`.

## [2.4.0] - 2026-11-14

The changes of 2.2.0, 2.3.0 (both 2026-11-04) and 2.4.0, not split by version.

Device account sign-in: a device that signs in to a cloud account with an OAuth 2.0 authorization code (Netatmo
first) can be connected from the UI through the orchestrator. Needs RIoT2.Core 2.4.0; existing plugins still load.

- Changed: built on `RIoT2.Core.Node` and `RIoT2.Core.Hosting` 2.4.0.
- Added: `POST /api/device/{id}/authorization/start` (`{ redirectUri, state }` → `{ authorizeUrl }`) and
  `POST /api/device/{id}/authorization/complete` (`{ code, redirectUri }`), `Admin` policy, for a device that
  implements `IDeviceWithAuthorization`, called through `DeviceCalls` with a 30 s timeout. Errors are
  `{ "message": ... }`: 400 for an empty field or a device without sign-in, 404 for an unknown device, 409 when the
  device's configuration lacks what the sign-in needs (`DeviceNotReadyException`), 502 for any other failure. The
  code and the state are never logged.
- Added: `GET /api/device/status` includes `authorization` (`state`, `account`, `message`) for such a device; it is
  omitted for the others.
- Changed: the device endpoints moved from `Program.cs` to `DeviceEndpoints.cs`; routes and policies are unchanged.
- Tests: `DeviceAuthorizationEndpointTests` covers the routes, their errors and the status.
- Changed: the images include ffmpeg, which the Eufy Security devices' snapshot command of RIoT2.Net.Devices 2.2.0
  uses to turn a camera's live video frame into a JPEG.
- Changed: the images include Node.js 24 (the official binary, copied from the `node:24` image), which runs eufy-sdk
  for the Eufy Security (eufy-sdk) device of RIoT2.Net.Devices 2.2.0.

## [2.1.0] - 2026-11-04

- Changed: built on `RIoT2.Core.Node` 2.3.0 ([ADR 0019](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/adr/0019-forecasts-and-command-plans.md)),
  so plugins can report forecast series (`ForecastSeries`). Install RIoT2.Net.Devices 2.1.0 with it or after it;
  2.0.0 plugins still load.

## [2.0.0] - 2026-11-03

Core 2.0 ([I45](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-3-4.md#i45-core-20-remove-compatibility-layers-m)). **Breaking for plugins**: the node refuses a plugin built on Core 1.x, so
install RIoT2.Net.Devices and RIoT2.Net.RasPi.Devices 2.0.0 with it ([upgrading guide](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/guides/upgrading.md#core-20)).

- Changed: built on `RIoT2.Core.Node` and `RIoT2.Core.Hosting` 2.0.0.
- Removed: the `RIoT2.Core` facade the node shipped for plugins built before Core 1.13.0, and
  Newtonsoft.Json, which came with Core. A plugin that uses Newtonsoft.Json packs its own; Devices
  2.0.0 does (Google.Apis needs it).
- Tests: the previous-target-framework fixture (`Tests/LegacyPlugin`) is built on
  `RIoT2.Core.Devices`, and the packed Devices plugin is started through `DeviceCalls`.

## [1.15.0] - 2026-11-02

Async-first plugins ([I41](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-3-4.md#i41-async-first-plugins-and-the-plugin-template-m)), with RIoT2.Core 1.23.0, which plugins built on Core 1.23.0 (Devices
1.7.0, RasPi.Devices 1.6.0, `dotnet new riot2-plugin`) need. No port, user, volume, variable or
behaviour changes; older plugins keep working.

- Changed: the node calls devices only through Core's `DeviceCalls`: async devices are awaited, and
  legacy synchronous ones run on the thread pool (as before).
- Tests: `TemplatePluginInstallsAndLoadsIntoNode` creates a plugin with `dotnet new riot2-plugin`
  from the template package of the node's Core version, publishes it like a release, and loads,
  starts, refreshes, commands and stops its device; the build's `PackTemplatePlugin` target makes it.

## [1.14.0] - 2026-11-02

Verified plugin updates ([I35](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-3-4.md#i35-verified-plugin-updates-m), [design 7.2](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/design/desired-state-configuration.md) phase 4, backlog item 5), with
RIoT2.Core 1.19.0, which plugins built on Core 1.19.0 need. No port, user, volume or environment
changes; `Plugins.new/` and `Plugins.previous/` appear next to `/app/Plugins` during an update.

- Changed: the plugin check before each configuration reads the package's `<url>.sha256` sidecar
  and compares it with the installed manifest's `sha256` (the file name, as before, without a
  sidecar or for a package installed by an older node), instead of a `HEAD` request.
  A changed package is downloaded, its hash verified, extracted into `Plugins.new/` and checked
  for `coreVersion` (the same Core major and a minor no newer than the node's). A refused package
  never touches `Plugins/`: the devices run with the installed plugins and the status is `failed`
  with the reason.
- Changed: at the next start the contents of `Plugins/` move to `Plugins.previous/` and those of
  `Plugins.new/` to `Plugins/`; until then nothing is deleted. A package installed at this start
  that doesn't load (a DLL fails, or no plugin) is rolled back and the node exits with code 75,
  once; it isn't installed again (`Data/plugins.rejected.json`, delete it to retry). A first
  install, with no plugins before it, stays with what of it loaded and logs why.
- Fixed: after a restart for a new package, the node started with the saved configuration that
  named the previous package, installed that one again, and so alternated between the two packages
  on every start. It now saves the new configuration before it restarts.
- Fixed: right after an install the node reported, and compared against, the previous package's
  manifest, so it downloaded the new package once more and restarted again.
- Changed: a plugin DLL that fails to load no longer stops the other plugins from loading
  (`PluginLoader`). The `plugin-metadata` HTTP client is now `plugins` (5-minute timeout, the
  outbound URL policy for `plugin`).

## [1.13.0] - 2026-11-02

The optional security mode's seams ([I34](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i34-security-seams-with-the-mode-fixed-at-off-m), [design 7.5](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/design/security-mode.md) phase S0), with RIoT2.Core 1.18.0, which plugins
built on Core 1.18.0 need. No port, user, volume or JSON changes; with the default mode `off`
nothing is enforced.

- Added: every endpoint has a policy. The node's routes are `Viewer`; a plugin action without its
  own policy gets `Viewer` for `GET` and `Operator` otherwise (`DefaultPolicyConvention`), so the
  Devices webhook is `Operator` and its downloads `Viewer`. `/health` is anonymous. The
  `LocalTrust` scheme passes every policy while the mode is `off`.
- Added: `RIOT2_SECURITY_MODE` (only `off` is accepted; `audit` or `on` stops the start),
  `RIOT2_SECURITY_FEATURES`, `RIOT2_API_KEY` (sent in `X-RIoT2-Key` when the node fetches its
  configuration from the orchestrator) and `RIOT2_CORS_ORIGINS`.
- Added: `RIOT2_MQTT_TLS` and `RIOT2_MQTT_CA_FILE` connect to a TLS broker.
- Changed: the plugin metadata request and every `Web` request of a plugin pass the outbound URL
  policy (allow-all while `off`).

## [1.12.1] - 2026-11-02

Supply chain ([I33](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i33-supply-chain-s)). No port, user, volume, variable or JSON changes.

- Build: the Dockerfile's base images are pinned by digest (`<image>:<tag>@sha256:...`), rebuilt on
  the current .NET 10 / base image patches. Renovate updates the digests.
- The image carries an SPDX SBOM and a provenance attestation; the tag now names an image index.
  `docker pull` and compose are unaffected.
- Build: `renovate.json` extends the shared Renovate preset ([I33](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i33-supply-chain-s)). Renovate opens grouped
  update pull requests once the app is installed (MA7).

## [1.12.0] - 2026-11-02

Nullable reference types ([I32](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i32-nullable-reference-types-m)), with RIoT2.Core 1.17.0. No port, user, volume, variable or
JSON changes. Install it before plugins built on Core 1.17.0 (Devices 1.6.0, RasPi.Devices 1.5.0);
older plugins keep working.

- Build: nullable is enabled in the node and its tests (shared `Directory.Build.props`); CI fails on
  a nullable warning.
- Plugin controllers are built with nullable too. MVC keeps treating their non-nullable request
  members as optional (`SuppressImplicitRequiredAttributeForNonNullableReferenceTypes`), so a
  request it accepted before is still accepted.
- The startup code resolves its services with `GetRequiredService`.

## [1.11.1] - 2026-11-02

With RIoT2.Core 1.16.1. No port, user, volume, variable or JSON changes.

- Fixed: a device whose start or refresh times out (an HTTP timeout) is in the error state with the
  reason, instead of stopped without one (Core's `AsyncDeviceBase`, [I31](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i31-async-cleanup-part-2-and-threading-analyzers-m)).
- Build: the threading analyzers ([I31](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i31-async-cleanup-part-2-and-threading-analyzers-m)) run in every project from the shared
  `Directory.Build.props` and `.editorconfig`: a blocking wait, `async void` or an unobserved task
  fails the CI build. No change to the shipped binaries.

## [1.11.0] - 2026-11-02

Typed device options ([I30](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i30-typed-device-options-m)), with RIoT2.Core 1.16.0. No port, user, volume, variable or JSON
changes. Install it before plugins built on Core 1.16.0 (Devices 1.4.0); older plugins keep working.

- Added: `GET /api/device/configuration/templates` lists `parameterDefinitions` and every
  parameter key of devices with typed options.
- Fixed: devices find their parameters whatever the case of the key (divergence C1): the
  configuration download camel-cases keys, and the node's `DeviceBase` now matches them
  case-insensitively, for every installed plugin.
- Added (tests only): `PluginCompatibilityTests` packs the Devices plugin with
  Core's `RIoT2.Core.Devices.Build` while the tests build (into `PackedPlugin/`), checks the zip's
  `.sha256` sidecar and manifest, extracts it and loads it the way `loadPlugins` does ([I29](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i29-plugin-packaging-s)).

## [1.10.0] - 2026-11-01

Narrow Core references ([I28](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i28-narrow-references-and-generated-models-m), plan M1 step 4), with RIoT2.Core 1.14.0. No port, user, volume,
variable or JSON changes.

- Changed: the node compiles against `RIoT2.Core.Node` and `RIoT2.Core.Hosting`, and ships the
  `RIoT2.Core` facade only at run time (`ExcludeAssets="compile"`), so plugins built before Core
  1.13.0 still load (`PluginCompatibilityTests`).
- Note: plugins built against Core 1.14.0 (RIoT2.Net.Devices and RIoT2.Net.RasPi.Devices 1.3.0)
  need this version: a node with an older Core doesn't load them. Update the node first.

## [1.9.0] - 2026-11-01

Core package split ([I27](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i27-core-package-split-m)), with RIoT2.Core 1.13.0. No port, user, volume, variable or JSON
changes.

- Changed: the node runs on the split Core packages (`RIoT2.Core.Contracts`, `.Mqtt`, `.Http`,
  `.Devices`, `.Node`) through the `RIoT2.Core` facade, and shares all of them with its plugins
  (`PluginHostContract`'s `RIoT2.Core` prefix). Plugins built against an older RIoT2.Core load as
  before: their types resolve through the facade.
- Tests: the legacy plugin fixture stays on RIoT2.Core 1.12.0, from before the split, so
  `PluginCompatibilityTests` loads a real pre-split binary; the sharing test covers every package.

## [1.8.0] - 2026-11-01

System.Text.Json on the wire ([I25](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i25-systemtextjson-on-the-wire-m)), with RIoT2.Core 1.11.0. No port, user, volume or
variable changes, and the MQTT and HTTP JSON is the same.

- Changed: plugins run on Core 1.11.0, whose `Json` helpers use System.Text.Json. A plugin built
  for an older Core keeps working (the legacy-plugin test proves it, and the Devices and RasPi
  tests pass on 1.11.0). What a plugin can notice: an `object` member read from JSON holds a
  `JsonElement` for an object or array (it was a `JObject`), invalid JSON throws
  `System.Text.Json.JsonException`, and `FindValue`/`SetValue` support a JSONPath subset (see the
  Core changelog).
- Changed: the Debug-only local configuration file is read with `Json.Deserialize`.

## [1.7.0] - 2026-11-01

Metrics ([I22](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i22-metrics-m), design 7.4 phase 4), with RIoT2.Core 1.10.0.
No port, user or volume changes; plugins built for Core 1.9 keep working.

- Added: `OTEL_EXPORTER_OTLP_ENDPOINT` exports `riot2.node.devices` (by state), `riot2.node.device_restarts`,
  `riot2.node.commands` (by outcome), `riot2.node.reports.published`/`dropped`, `riot2.node.config_applies`
  (applied, failed, unchanged), `riot2.mqtt.*`, ASP.NET Core and runtime metrics over OTLP, with the node
  id as `service.instance.id`; `RIOT2_TRACING=true` adds traces. Unset, nothing is exported.
- Fixed: the README's paragraph on Debug builds, which lost its first words in 1.6.0.

## [1.6.0] - 2026-11-01

Consistent logging ([I20](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i20-consistent-logging-s), design 7.4 phase 2), with RIoT2.Core 1.9.0.

- Changed: logging comes from `AddRIoT2Logging()` (RIoT2.Core.Hosting). The console and
  `Logs/RIoT2.log` get the same lines, in a new format (`<time> [INF] <category>: <message>`),
  or compact JSON with `RIOT2_LOG_FORMAT=json`; `RIOT2_LOG_LEVEL` sets the level. Files roll
  daily and at 50 MB, 14 are kept (before: daily, no limit). The node's logger and the plugins'
  loggers share the host's pipeline, so ASP.NET Core's messages are in the file too.
- Added: a command's `correlationId` is on every line logged while it runs, the device's
  included (Core's `NodeMqttService`).
- Removed: the `Logging` sections of `appsettings.json` and the direct Serilog package
  references.

## [1.5.0] - 2026-10-14

Desired-state configuration ([I16](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i16-desired-state-configuration-for-net-nodes-m)). Built on `RIoT2.Core` 1.8.0. No port, user,
volume or variable changes; the 1.2.0 plugins keep working. Update in any order with the
orchestrator.

- Added: the node advertises `desired-state/1` and publishes its configuration status, retained,
  on `riot2/node/{id}/status`. A configuration command whose `hash` it already runs (Orchestrator
  1.5.0) is answered with the status, without a download or a plugin package check, so reconnects
  and orchestrator restarts cost nothing.
- Added: the applied configuration is saved to `Data/configuration.applied.json` (under the
  content root: `/app/Data` in the image) and applied at the next start, before the node connects,
  so devices run while the orchestrator is down.
- Changed: a failed configuration download keeps the current configuration and is reported as
  `failed`; before, it was ignored silently.
- Changed: the node's presence and last will are retained, like the firmware's.
- Fixed: the plugin loader no longer tries to create abstract types such as Core's `PluginBase`,
  which logged `Failed loading plugin` at every start when `RIoT2.Core.dll` was in `Plugins/`.
- Changed: applying a configuration moved from `Program.cs` to `Services/DeviceConfigurationApplier.cs`.

## [1.4.0] - 2026-10-14

Command results ([I15](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-2.md#i15-command-results-and-api-v2-m)). Built on `RIoT2.Core` 1.7.0. No port, user, volume or variable
changes; the 1.2.0 plugins keep working. Update in any order with the orchestrator.

- Added: the node advertises `command-result/1` and answers every command that carries a
  `correlationId` (Orchestrator 1.4.0 sends one) on `riot2/node/{id}/command/result`: `executed`,
  `failed`, `unknownCommand`, `rejected` or `duplicate`. A redelivered command runs only once (a
  redelivery of a failed command gets the same failure, `duplicate` means it was executed). A
  command that arrives before the device or its configuration is ready is answered `rejected`, so
  the orchestrator sends it again.

## [1.3.1] - 2026-10-14

Images for the compose install ([I12](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-0-1.md#i12-one-command-install-s)). No code, port, user or variable changes.

- Added: both images have a Docker `HEALTHCHECK` on `/health`, which includes the broker
  connection. The arm64 image installs `wget` for it.
- Fixed: the version shown for the node came from `Data/Manifest.json` in the image, which a
  mounted `Data/` hid (bind mount) or kept from the first image (named volume). The image now
  keeps the manifest at `/app/Manifest.json`, and the entrypoint copies it into `Data/` on every
  start.

## [1.3.0] - 2026-10-14

Plugin configuration and conformance ([I10](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-0-1.md#i10-plugin-configuration-and-conformance-m)). Built on `RIoT2.Core` 1.5.0. Upgrade the node
before the Devices and RasPi.Devices `1.2.0` plugins: they are built on `PluginBase`, which an older
node doesn't have. Older plugins keep loading.

- Changed: `PluginLoadContext` shares the assemblies listed in Core's
  `PluginHostContract.SharedAssemblyPrefixes` (`RIoT2.Core*` and the DI and logging abstractions),
  instead of a list of its own.
- Changed: `GET /api/device/configuration/templates` builds each template with Core's
  `DeviceTemplates.Create`. Fixed: the default template of a refreshable device without its own
  template had the schedule `0 * * * *`, which Quartz rejects; it is now `0 * * ? * * *`.

## [1.2.1] - 2026-10-13

Async cleanup, part 1 ([I09](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-0-1.md#i09-async-cleanup-part-1-s)). Built on `RIoT2.Core` 1.4.0. No deployment change is needed.

- Changed: device reports are published in the order the devices raised them, through a bounded
  queue of 1,000 (the oldest report is dropped and logged when it is full).
- Changed: a new plugin package is downloaded with `DownloadPluginPackageAsync`, without blocking a
  thread while the configuration is applied.

## [1.2.0] - 2026-10-13

MQTT client robustness ([I08](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-0-1.md#i08-mqtt-client-robustness-m)). Built on `RIoT2.Core` 1.3.0. No deployment change is needed.

- Changed: the node publishes and subscribes at QoS 1, keeps at most 10,000 outgoing messages
  while the broker is unreachable (the oldest are dropped and logged), and logs a failing MQTT
  handler instead of losing it.
- Added `RIOT2_MQTT_PORT` (default 1883) for a broker on another port.
- Added: `/health` reports the broker connection; it is unhealthy (HTTP 503) while the node is
  disconnected, like the orchestrator's.

## [1.1.0] - 2026-10-13

Typed configuration ([I07](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-0-1.md#i07-typed-configuration-s)). Built on `RIoT2.Core` 1.2.0, which also fixes a crash when the MQTT
service was stopped twice at the same time (I06). No deployment change: the variable names are the
same.

- Changed: `NodeOptions` reads and validates every setting at startup and replaces
  `NodeEnvironmentValidator`. A start with missing or invalid settings fails with one message that
  lists them all, for example `Invalid node configuration: RIOT2_NODE_ID is required; RIOT2_NODE_URL
  must be an absolute http or https URL.` `ConfigurationService` receives `IOptions<NodeOptions>`.
  The settings can also come from `appsettings.json` or the command line; environment variables
  still take precedence over `appsettings.json`.

## [1.0.2] - 2026-10-12

Restart only changed devices ([I04](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/increments/phase-0-1.md#i04-restart-only-changed-devices-s)).
No deployment change; the 1.0.1 plugins keep working.

- Changed configuration application to `DeviceServiceBase.ReconfigureChangedDevicesAsync`. A
  configuration message restarts only the devices whose entry was added, changed or removed, plus
  configured devices that are not running. Reconnects, orchestrator restarts and saves of other
  devices no longer restart every device or cancel their commands
  ([backlog item 18](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/backlog/open-issues.md)).
- Changed the Core pin to `RIoT2.Core` 1.1.0.

## [1.0.1] - 2026-10-12

Includes the I01 publish fix (backlog item 20). No deployment change. Install the 1.0.1 plugin zips after this image.

- Changed both Dockerfiles: the GitHub Packages token is the BuildKit secret `nuget_token` and is
  no longer stored in an image layer. The `NUGET_AUTH_TOKEN` build argument is gone.
  `Data/Manifest.json` is written in the image from the `VERSION` and `IMAGE_TAG` build arguments
  instead of being injected with `docker commit`.
- CI: every push runs the tests (with RIoT2.Net.Devices cloned next to this repository), both
  image builds and a secret scan; a tag validates before it pushes the images.
- Fixed (backlog item 20): `dotnet publish` and a local `docker build` no longer copy local runtime
  data into the output. `Data/` (node configuration, Firebase service account, price cache),
  `Logs/`, local `Plugins/` and `appsettings.Development.json` are excluded from publish, and
  `.dockerignore` excludes `Data`, `Logs` and `Plugins`. Local plugin DLLs are still copied to the
  build output for debugging; the hand-maintained list of 20 plugin DLLs became one wildcard.

## [1.0.0] - 2026-10-12

Built on `RIoT2.Core` 1.0.1 and .NET 10. Install the Devices and RasPi.Devices `1.0.0` plugins only
after this image; see the
[upgrade notes](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/guides/upgrading.md).

- Changed the node target framework and Docker images to .NET 10; arm64 runtime now uses
  `aspnet:10.0-noble-arm64v8`.
- Changed package pins to `RIoT2.Core` 1.0.1, `Serilog.AspNetCore` 10.0.0 and
  `Serilog.Sinks.File` 7.0.0 through central package management.
- Removed the explicit `Microsoft.Extensions.Logging` package reference because ASP.NET Core
  `net10.0` provides it.
- Added a legacy-plugin compatibility fixture that targets `net9.0` intentionally and verifies it
  loads through `PluginLoadContext` in the `net10.0` node.
- Documentation: `AGENTS.md` is the AI instruction file, `CLAUDE.md` imports it, and operational
  hand-off notes were removed from the README.

## [0.1.62] - 2026-09-23

### Changed

- The node targets `RIoT2.Core` 0.1.43 and should be released together with compatible plugin
  packages.
- Plugin load contexts share the host's `RIoT2.Core`, DI and logging assemblies so plugin-local
  copies do not create incompatible contract types.
- Startup fails fast when `RIOT2_NODE_ID`, `RIOT2_NODE_URL` or `RIOT2_MQTT_IP` is missing, and
  validates that `RIOT2_NODE_URL` is an absolute `http` or `https` URL.

### Added

- Hardware-free integration tests cover the MQTT background service, command/report services,
  device service, scheduler, configuration coordinator and EasyPLC driver with loopback transports.

### Fixed

- MQTT command handling admits work without blocking the receive callback, keeps configuration
  updates responsive, bounds admitted command work, cancels old-generation work and awaits shutdown.

## Earlier versions

Tags `0.1.0` through `0.1.61`. See `git log` and the tags; there are no release notes for them in
the migrated documentation.
