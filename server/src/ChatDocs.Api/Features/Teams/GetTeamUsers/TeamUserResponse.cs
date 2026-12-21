namespace ChatDocs.Api.Features.Teams.GetTeamUsers;

public record TeamUserResponse(
    Guid UserId,
    string Username,
    string Email,
    List<string> Role
);