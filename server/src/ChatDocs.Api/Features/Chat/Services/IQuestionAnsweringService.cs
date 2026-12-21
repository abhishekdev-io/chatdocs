using ChatDocs.Api.Features.Chat.Services.Dto;

namespace ChatDocs.Api.Features.Chat.Services;

public interface IQuestionAnsweringService
{
    Task<AskQuestionResponse> AnswerAsync(
        string question,
        IReadOnlyList<ChatHistoryItem>? history,
        CancellationToken ct);
}
