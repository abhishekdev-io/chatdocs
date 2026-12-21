namespace ChatDocs.Api.Features.Teams.GetAllTeams;

public record TeamsResponse(
    Guid Id,
    string Name,
    string Description,
    DateTimeOffset CreatedAt
);
