namespace ChatDocs.Api.Domain.Entities;

public class Conversation
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = "New Chat";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } 
    public bool IsDeleted { get; set; }
    public ICollection<ChatMessage> Messages { get; set; } = [];
}
