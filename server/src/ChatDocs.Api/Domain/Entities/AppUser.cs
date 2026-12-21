using Microsoft.AspNetCore.Identity;

namespace ChatDocs.Api.Domain.Entities;

public class AppUser : IdentityUser<Guid>
{
    public DateTimeOffset CreatedAt { get; set; }
    = DateTimeOffset.UtcNow;
    public bool IsActive { get; set; } = true;
    public string AvatarUrl { get; set; } = string.Empty;
    public ICollection<TeamUser> TeamUsers { get; set; } = [];
}
