using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Features.Documents.GetAllMyDocs;
using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Documents.GetMyDocs;

public static class GetMyDocs
{
    
    public static IEndpointRouteBuilder MapEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapGet("/documents", Handle)
            .WithTags("Documents")
            .RequireAuthorization();
        
        return app;
    }

    private static async Task<Ok<List<DocumentResponse>>> Handle(
        AppDbContext context,
        ICurrentUser currentUser,
        CancellationToken ct)
    {
        var query = context.Documents
            .AsNoTracking();

        if (!currentUser.IsInRole("Admin"))
        {
            query = query.Where(d =>
                d.TeamDocuments.Any(td =>
                    td.Team.TeamUsers.Any(ut =>
                        ut.UserId == currentUser.UserId)));
        }

        var documents = await query
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new DocumentResponse(
                d.Id,
                d.Title,
                d.FileName,
                d.ContentType,
                d.FileSize,
                d.CreatedAt,
                d.Status.ToString()))
            .ToListAsync(ct);
        
        return TypedResults.Ok(documents);
    }
}
