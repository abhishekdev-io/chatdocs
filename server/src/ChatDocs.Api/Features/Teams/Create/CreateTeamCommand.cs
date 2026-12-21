namespace ChatDocs.Api.Features.Teams.Create;

public record CreateTeamCommand(
    string Name,
    string Description
);