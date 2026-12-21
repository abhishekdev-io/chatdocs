namespace ChatDocs.Api.Domain.Entities;

public class TeamDocument
{
    public Guid DocumentId { get; set; }
    public Guid TeamId { get; set; }
    public DateTimeOffset AssignedAt { get; set; } = DateTimeOffset.UtcNow;

    public Document Document { get; set; } = null!;
    public Team Team { get; set; } = null!;

}
