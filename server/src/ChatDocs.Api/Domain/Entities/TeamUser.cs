namespace ChatDocs.Api.Domain.Entities;

public class TeamUser
{
    public Guid UserId { get; set; }
    public Guid TeamId { get; set; }
    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;

    public AppUser AppUser { get; set; } = null!;
    public Team Team { get; set; } = null!;

}
