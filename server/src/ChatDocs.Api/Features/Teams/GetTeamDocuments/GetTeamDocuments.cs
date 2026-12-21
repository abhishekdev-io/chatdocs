using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Teams.GetTeamDocuments;

public static class GetTeamDocuments
{
    public static IEndpointRouteBuilder MapEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapGet("/teams/{teamId:guid}/documents", Handle)
            .WithTags("Teams")
            .RequireAuthorization();
        
        return app;
    }

    private static async Task<Ok<List<TeamDocumentResponse>>> Handle(
        AppDbContext context,
        Guid teamId,
        CancellationToken cancellationToken)
    {
        var teamExists = await context.Teams
            .AnyAsync(t => t.Id == teamId, cancellationToken);

        if (!teamExists)
            throw new KeyNotFoundException("Team not found.");

        var results = await context.TeamDocuments
            .AsNoTracking()
            .Where(td => td.TeamId == teamId)
            .Select(td => new TeamDocumentResponse(
                td.Document.Id,
                td.Document.Title,
                td.Document.FileName,
                td.Document.ContentType,
                td.Document.FileSize,
                td.Document.CreatedAt,
                td.Document.Status.ToString()
            )).ToListAsync(cancellationToken);
        
        
        return TypedResults.Ok(results);
    }
}
 