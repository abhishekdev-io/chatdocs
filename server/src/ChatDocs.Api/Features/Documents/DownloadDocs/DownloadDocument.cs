using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Infrastructure.Persistence;
using ChatDocs.Api.Infrastructure.FileStorage;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Documents.DownloadDocs;

public static class DownloadDocument
{
    public static IEndpointRouteBuilder MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/documents/{id:guid}/download", Handle)
            .WithTags("Documents")
            .RequireAuthorization();

        return app;
    }
 
    private static async Task<Results<FileStreamHttpResult, NotFound>> Handle(
        Guid id,
        AppDbContext context,
        ICurrentUser currentUser,
        IFileStorage storage,
        CancellationToken ct)
    {
        var query = context.Documents.AsNoTracking().Where(d => d.Id == id);

        if (!currentUser.IsInRole("Admin"))
        {
            var userId = currentUser.UserId;

            query = query.Where(d =>
                d.TeamDocuments.Any(td =>
                    td.Team.TeamUsers.Any(tu => tu.UserId == userId)));
        }

        var document = await query
            .Select(d => new { d.StoragePath, d.FileName, d.ContentType })
            .FirstOrDefaultAsync(ct);

        if (document is null)
            return TypedResults.NotFound();

        var stream = await storage.GetAsync(document.StoragePath, ct);

        if (stream is null)
            return TypedResults.NotFound();

        return TypedResults.File(stream, document.ContentType, document.FileName);
    }
}
