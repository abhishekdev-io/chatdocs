using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Teams.GetAllTeams;

public static class GetAllTeams
{
    public static IEndpointRouteBuilder MapEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapGet("/teams", Handle)
            .WithTags("Teams")
            .RequireAuthorization();
        
        return app;
    }
 
    private static async Task<Ok<List<TeamsResponse>>> Handle(
        AppDbContext context,
        ICurrentUser currentUser,
        CancellationToken ct)
    {
        var query = context.Teams
            .AsNoTracking();

        if (!currentUser.IsInRole("Admin"))
        {
            query = query.Where(t =>
                t.TeamUsers.Any(ut =>
                    ut.UserId == currentUser.UserId));
        }

        var teams = await query
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TeamsResponse(
                t.Id,
                t.Name,
                t.Description,
                t.CreatedAt))
            .ToListAsync(ct);
        
        return TypedResults.Ok(teams);
    }

}
