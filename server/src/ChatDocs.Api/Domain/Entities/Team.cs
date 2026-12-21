namespace ChatDocs.Api.Domain.Entities;

public class Team
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<TeamUser> TeamUsers { get; set; } = [];
    public ICollection<TeamDocument> TeamDocuments { get; set; } = [];
}
