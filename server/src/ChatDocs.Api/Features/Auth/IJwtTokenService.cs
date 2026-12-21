namespace ChatDocs.Api.Features.Auth
{
    public interface IJwtTokenService
    {
        Task<string> GenerateToken(
        Guid userId,
        string email,
        IList<string> roles);
    }
}