namespace ChatDocs.Api.Features.Documents.Upload;

public record UploadDocumentCommand(
    IFormFile File,
    string Description
);
