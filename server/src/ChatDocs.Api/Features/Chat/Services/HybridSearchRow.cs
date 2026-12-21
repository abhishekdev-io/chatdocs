namespace ChatDocs.Api.Features.Chat.Services;

public sealed class HybridSearchRow
{
    public Guid Id { get; set; }
    public Guid DocumentId { get; set; }
    public string DocumentTitle { get; set; } = string.Empty;
    public int PageNumber { get; set; }
    public string Content { get; set; } = string.Empty;
    public double RrfScore { get; set; }
} 