namespace ChatDocs.Api.Features.Teams.GetTeamDocuments;

public record TeamDocumentResponse(
    Guid Id,
    string Title,
    string FileName,
    string ContentType,
    long FileSize,
    DateTimeOffset UploadedAt,
    string ProcessingStatus
);
