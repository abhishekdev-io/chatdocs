using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Teams.Delete;

public static class DeleteTeam
{
    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/teams/{teamId:guid}", Handle)
            .WithTags("Teams")
            .RequireAuthorization(policy =>
                policy.RequireRole("Admin"));
    }
 
    private static async Task<IResult> Handle(
        Guid teamId,
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        var team = await context.Teams
            .FirstOrDefaultAsync(t => t.Id == teamId, cancellationToken);

        if (team is null)
            return Results.NotFound("team not found");

        context.Teams.Remove(team);

        await context.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }
}
