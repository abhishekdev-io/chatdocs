using System.Security.Claims;

namespace ChatDocs.Api.Common.AuthContext
{
    public class CurrentUserService(
        IHttpContextAccessor httpContextAccessor) : ICurrentUser
    {
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

        private ClaimsPrincipal? User =>
            _httpContextAccessor.HttpContext?.User;

        public Guid UserId =>
        Guid.TryParse(
            User?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User?.FindFirstValue("sub"),
            out var userId)
                ? userId
                : Guid.Empty;

        public string? Email =>
            User?.FindFirstValue(ClaimTypes.Email)
                ?? User?.FindFirstValue("email");

        public bool IsAuthenticated =>
            User?.Identity?.IsAuthenticated ?? false;

        public bool IsInRole(string role) =>
            User?.IsInRole(role) ?? false;
    }
}