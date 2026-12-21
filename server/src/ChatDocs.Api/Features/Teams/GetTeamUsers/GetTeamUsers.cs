using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Teams.GetTeamUsers;

public static class GetTeamUsers
{
    public static IEndpointRouteBuilder MapEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapGet("/teams/{teamId:guid}/users", Handle)
            .WithTags("Teams")
            .RequireAuthorization();
        
        return app;
    }
 
    private static async Task<Ok<List<TeamUserResponse>>> Handle(
        AppDbContext context,
        Guid teamId,
        CancellationToken cancellationToken)
    {
        var teamExists = await context.Teams
            .AnyAsync(t => t.Id == teamId, cancellationToken);

        if (!teamExists)
            throw new KeyNotFoundException("Team not found.");
        

        var users = await (
        from tu in context.TeamUsers
        join ur in context.UserRoles
            on tu.AppUser.Id equals ur.UserId into userRoles
        where tu.TeamId == teamId
        select new
        {
            User = tu.AppUser,
            Roles = userRoles
                .Join(
                    context.Roles,
                    ur => ur.RoleId,
                    role => role.Id,
                    (ur, role) => role.Name!
                )
                .ToList()
        })
        .AsNoTracking()
        .ToListAsync(cancellationToken);

        var result = users.Select(user => new TeamUserResponse(
            user.User.Id,
            user.User.UserName!,
            user.User.Email!,
            user.Roles
        )).ToList();

        return TypedResults.Ok(result);
    }
}
