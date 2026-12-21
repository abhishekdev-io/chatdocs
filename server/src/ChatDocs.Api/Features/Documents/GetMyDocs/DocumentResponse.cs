namespace ChatDocs.Api.Features.Documents.GetAllMyDocs;

public record DocumentResponse(
    Guid Id,
    string Title,
    string FileName,
    string ContentType,
    long FileSize,
    DateTimeOffset UploadedAt,
    string ProcessingStatus
);
