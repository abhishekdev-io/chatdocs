using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Teams.RemoveDocument;

public static class RemoveDocument
{
    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/teams/{teamId:guid}/documents/{documentId:guid}", Handle)
            .RequireAuthorization(policy => policy.RequireRole("Admin"))
            .WithTags("Teams");
    }
 
    private static async Task<IResult> Handle(
        Guid teamId,
        Guid documentId,
        AppDbContext context,
        CancellationToken ct)
    {
        var teamExists = await context.Teams
            .AnyAsync(x => x.Id == teamId, ct);

        if (!teamExists)
            return Results.NotFound("Team not found.");

        var documentExists = await context.Documents
            .AnyAsync(x => x.Id == documentId, ct);

        if (!documentExists)
            return Results.NotFound("Document not found.");

        var teamDocs = await context.TeamDocuments
            .FirstOrDefaultAsync(x =>
                x.TeamId == teamId &&
                x.DocumentId == documentId, ct);

        if (teamDocs is null)
            return Results.NotFound("Document is not assigned to this team.");


        context.TeamDocuments.Remove(teamDocs);

        await context.SaveChangesAsync(ct);

        return Results.NoContent();
    }

}
