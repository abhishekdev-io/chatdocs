namespace ChatDocs.Api.Features.Chat.Conversations.Create;

public sealed record CreateConversationResponse(
    Guid Id,
    string Title,
    DateTimeOffset CreatedAt
);