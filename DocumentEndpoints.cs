using RIoT2.Core.Security;
using RIoT2.Core.Utils;

namespace RIoT2.Net.Node;

/// <summary>
/// The node's documents folder (Core 2.5.0, <see cref="NodeDocuments"/>): files that devices write, such as monthly
/// reports, listed and downloaded by name. Read-only; a name is a plain file name, checked the same on every OS.
/// </summary>
internal static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder app, string folder = NodeDocuments.Folder)
    {
        app.MapGet("/api/node/documents", () => Results.Ok(NodeDocuments.List(folder)))
            .RequireAuthorization(SecurityPolicies.Viewer);

        app.MapGet("/api/node/documents/{name}", (string name) =>
        {
            if (!NodeDocuments.IsValidName(name))
                return Results.Json(new { message = "Not a document name." }, statusCode: StatusCodes.Status400BadRequest);
            var path = NodeDocuments.GetPath(folder, name);
            return File.Exists(path)
                ? Results.File(path, NodeDocuments.GetContentType(name), fileDownloadName: name)
                : Results.NotFound();
        }).RequireAuthorization(SecurityPolicies.Viewer);

        return app;
    }
}
