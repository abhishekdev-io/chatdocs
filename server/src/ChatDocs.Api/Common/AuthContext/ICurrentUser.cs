namespace ChatDocs.Api.Common.AuthContext
{
    public interface ICurrentUser
    {
        Guid UserId { get; }

        string? Email { get; }

        bool IsAuthenticated { get; }

        bool IsInRole(string role);
    }
}