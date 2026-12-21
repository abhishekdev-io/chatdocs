using ChatDocs.Api.Features.Chat.Conversations.GetAllMessagesByConversation;

namespace ChatDocs.Api.Features.Chat.Conversations.SendMessage;

public record SendMessageResponse(
    ChatMessageResponse UserMessage,
    ChatMessageResponse AssistantMessage);