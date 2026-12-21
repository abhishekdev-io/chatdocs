using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Teams.RemoveUser;

public static class RemoveTeamUser
{
    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/teams/{teamId:guid}/users/{userId:guid}", Handle)
            .RequireAuthorization(policy => policy.RequireRole("Admin"))
            .WithTags("Teams");
    }
 
    private static async Task<IResult> Handle(
        Guid teamId,
        Guid userId,
        AppDbContext context,
        CancellationToken ct
    )
    {
        var teamExists = await context.Teams
            .AnyAsync(x => x.Id == teamId, ct);
        
        if (!teamExists)
            return Results.NotFound("Team not found.");
        
        var userExists = await context.Users
            .AnyAsync(x => x.Id == userId, ct);

        if (!userExists)
            return Results.NotFound("User not found.");
        
        var teamUser = await context.TeamUsers
            .FirstOrDefaultAsync(x =>
                x.TeamId == teamId &&
                x.UserId == userId, ct);
        
        if (teamUser is null)
            return Results.NotFound("User is not part of this team.");

        context.TeamUsers.Remove(teamUser);
        await context.SaveChangesAsync(ct);

        return Results.NoContent();
    }
}
