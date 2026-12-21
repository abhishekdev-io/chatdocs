namespace ChatDocs.Api.Features.Chat.Services.Dto;

public sealed record ChatHistoryItem(
    string Role,
    string Content
);