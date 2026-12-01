using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RIoT2.Core;
using RIoT2.Core.Configuration;
using RIoT2.Core.Hosting;

namespace RIoT2.Net.Node.Tests;

/// <summary>The documents folder's routes (Core 2.5.0), as Program maps them.</summary>
[TestClass]
public class DocumentEndpointTests
{
    private string _folder = "";

    [TestInitialize]
    public void CreateFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), "riot2-node-documents-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
    }

    [TestCleanup]
    public void DeleteFolder() => Directory.Delete(_folder, recursive: true);

    [TestMethod]
    public async Task ListsAndDownloadsDocuments()
    {
        await File.WriteAllTextAsync(Path.Combine(_folder, "charging-2026-11-abc.csv"), "a;b\n1;2\n");
        await using var app = await StartAsync(_folder);
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var list = JsonDocument.Parse(await client.GetStringAsync(Constants.ApiNodeDocumentsUrl));
        var document = list.RootElement.EnumerateArray().Single();
        Assert.AreEqual("charging-2026-11-abc.csv", document.GetProperty("name").GetString());
        Assert.AreEqual("text/csv", document.GetProperty("contentType").GetString());

        using var response = await client.GetAsync(Constants.ApiNodeDocumentUrl.Replace("{name}", "charging-2026-11-abc.csv"));
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual("charging-2026-11-abc.csv", response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        Assert.AreEqual("a;b\n1;2\n", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task AMissingFolderListsNothing()
    {
        await using var app = await StartAsync(Path.Combine(_folder, "missing"));
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        Assert.AreEqual("[]", await client.GetStringAsync(Constants.ApiNodeDocumentsUrl));
        using var response = await client.GetAsync("/api/node/documents/none.csv");
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    [DataRow("..%2Fsecret.txt")]
    [DataRow("..%5Csecret.txt")]
    [DataRow("%2E%2E")]
    [DataRow(".secret")]
    [DataRow("a%20b.csv")]
    public async Task PathsAreRefused(string name)
    {
        await File.WriteAllTextAsync(Path.Combine(_folder, "secret.txt"), "secret");
        await using var app = await StartAsync(Path.Combine(_folder, "documents"));
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var response = await client.GetAsync("/api/node/documents/" + name);

        Assert.IsTrue(response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound, $"{name}: {response.StatusCode}");
        StringAssert.DoesNotMatch(await response.Content.ReadAsStringAsync(), new System.Text.RegularExpressions.Regex("secret$"));
    }

    private static async Task<WebApplication> StartAsync(string folder)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        builder.Services.AddRIoT2Security(new SecurityOptions());
        var app = builder.Build();
        app.UseRIoT2Security();
        app.MapDocumentEndpoints(folder);
        await app.StartAsync();
        return app;
    }
}
