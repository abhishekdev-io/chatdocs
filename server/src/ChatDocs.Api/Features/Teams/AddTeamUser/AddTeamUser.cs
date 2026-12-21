using ChatDocs.Api.Common.Validation;
using ChatDocs.Api.Domain.Entities;
using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Teams.AddTeamUser;

public static class AddTeamUser
{
    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/teams/{teamId:guid}/users", Handle)
            .RequireAuthorization(policy => policy.RequireRole("Admin"))
            .WithTags("Teams")
            .AddEndpointFilter<ValidationFilter<AddTeamUserCommand>>();
    }
 
    private static async Task<IResult> Handle(
        Guid teamId,
        AddTeamUserCommand request,
        AppDbContext context,
        CancellationToken ct
    )
    {
        var teamExists = await context.Teams
            .AnyAsync(x => x.Id == teamId, ct);
        
        if (!teamExists)
            return Results.NotFound("Team not found.");
        
        var userExists = await context.Users
            .AnyAsync(x => x.Id == request.UserId, ct);

        if (!userExists)
            return Results.NotFound("User not found.");
        
        var alreadyAssigned = await context.TeamUsers
            .AnyAsync(x =>
                x.TeamId == teamId &&
                x.UserId == request.UserId, ct);
        
        if (alreadyAssigned)
            return Results.Conflict("User is already assigned to this team.");
        
        var teamUser = new TeamUser
        {
            TeamId = teamId,
            UserId = request.UserId
        };

        context.TeamUsers.Add(teamUser);
        await context.SaveChangesAsync(ct);

        return Results.NoContent();
    }
}
