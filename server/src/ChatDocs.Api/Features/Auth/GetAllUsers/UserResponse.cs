namespace ChatDocs.Api.Features.Auth.GetAllUsers;

public record UserResponse(
    Guid UserId,
    string Username,
    string Email,
    List<string> Role
);