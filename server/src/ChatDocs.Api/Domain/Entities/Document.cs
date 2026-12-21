using ChatDocs.Api.Domain.Enums;

namespace ChatDocs.Api.Domain.Entities;

public class Document
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string? ContentHash { get; set; }
    public int PageCount { get; set; }
    public string StoragePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/pdf";
    public long FileSize { get; set; }
    public DateTime? ProcessingStartedAt { get; set; }

    public DocumentStatus Status { get; set; } = DocumentStatus.Uploaded;

    public Guid UploadedBy { get; set; }
    public AppUser UploadedByUser { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<DocumentChunk> Chunks { get; set; } = [];
    public ICollection<TeamDocument> TeamDocuments { get; set; } = [];
}
