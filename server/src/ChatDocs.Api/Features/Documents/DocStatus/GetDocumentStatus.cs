using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Documents.DocStatus;

public static class GetDocumentStatus
{
    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/documents/{documentId:guid}/status", Handle)
            .WithTags("Documents")
            .RequireAuthorization();
    }
 
    private static async Task<IResult> Handle(
        Guid documentId,
        AppDbContext context,
        CancellationToken ct)
    {
        var document = await context.Documents
            .Where(x => x.Id == documentId)
            .Select(x => new
            {
                x.Id,
                x.Status,
                x.UpdatedAt
            })
            .FirstOrDefaultAsync(ct);

        if (document is null)
            return Results.NotFound(
                "Document not found.");

        return Results.Ok(new
        {
            DocumentId = document.Id,
            Status = document.Status.ToString(),
            document.UpdatedAt
        });
    }
}
