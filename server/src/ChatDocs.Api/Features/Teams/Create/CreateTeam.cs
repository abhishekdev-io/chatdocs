using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Common.Validation;
using ChatDocs.Api.Domain.Entities;
using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Teams.Create;

public static class CreateTeam
{
    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/teams", Handle)
            .WithTags("Teams")
            .RequireAuthorization(policy =>
                policy.RequireRole("Admin"))
            .AddEndpointFilter<ValidationFilter<CreateTeamCommand>>();
    }

    private static async Task<IResult> Handle(
        CreateTeamCommand request,
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();

        var exists = await context.Teams
            .AnyAsync(t => t.Name == name, cancellationToken);

        if (exists)
            return Results.Conflict(name);

        var team = new Team
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Description = request.Description.Trim()
        };

        context.Teams.Add(team);

        await context.SaveChangesAsync(cancellationToken); 

        return Results.Created();
    }


}
