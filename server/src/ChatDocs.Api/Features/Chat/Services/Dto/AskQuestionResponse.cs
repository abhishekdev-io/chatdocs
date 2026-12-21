namespace ChatDocs.Api.Features.Chat.Services;

public record AskQuestionResponse(
    string Answer,
    List<SourceReference> Sources
);

public record SourceReference(
    int GroupNumber,
    Guid DocumentId,
    string DocumentTitle,
    int PageNumber
);
