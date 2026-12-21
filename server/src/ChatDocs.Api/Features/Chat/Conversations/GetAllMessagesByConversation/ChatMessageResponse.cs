using ChatDocs.Api.Features.Chat.Services;

namespace ChatDocs.Api.Features.Chat.Conversations.GetAllMessagesByConversation;

public record ChatMessageResponse(
    Guid Id,
    string Role,
    string Content,
    List<SourceReference>? Sources,
    DateTimeOffset CreatedAt
);