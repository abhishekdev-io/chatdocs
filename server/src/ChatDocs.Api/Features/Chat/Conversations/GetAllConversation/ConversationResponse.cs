namespace ChatDocs.Api.Features.Chat.Conversations.GetAllConversation;

public record ConversationResponse(
    Guid Id,
    string Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);
