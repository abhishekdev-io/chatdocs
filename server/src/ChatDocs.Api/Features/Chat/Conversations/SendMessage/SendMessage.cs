using System.Text.Json;
using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Common.Validation;
using ChatDocs.Api.Domain.Entities;
using ChatDocs.Api.Features.Chat.Conversations.GetAllMessagesByConversation;
using ChatDocs.Api.Features.Chat.Services;
using ChatDocs.Api.Features.Chat.Services.Dto;
using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Chat.Conversations.SendMessage;

public record SendMessageCommand(string Message);

public static class SendMessage
{
    public static void MapEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapPost("/chat/conversations/{conversationId:guid}/messages", Handle)
        .RequireAuthorization()
        .WithName("SendMessage")
        .WithTags("Chat")
        .Produces<AskQuestionResponse>(StatusCodes.Status200OK)
        .ProducesValidationProblem(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .AddEndpointFilter<ValidationFilter<SendMessageCommand>>();
    }
     
    private static async Task<Results<Ok<SendMessageResponse>, NotFound>> Handle(
        [FromBody]SendMessageCommand request,
        [FromRoute]Guid conversationId,
        [FromServices]AppDbContext context,
        [FromServices]ICurrentUser currentUser,
        [FromServices]IQuestionAnsweringService questionAnsweringService,
        CancellationToken cancellationToken)
    {
        var message = request.Message.Trim();

        var conversation = await context.Conversations
            .FirstOrDefaultAsync(
                c => c.Id == conversationId
                    && c.UserId == currentUser.UserId,
                cancellationToken);

        if(conversation is null)
            return TypedResults.NotFound();

        var previousMessages = await context.ChatMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .Take(10)
            .ToListAsync(cancellationToken);

        var history = previousMessages
            .OrderBy(m => m.CreatedAt)
            .ThenBy(m => m.Id)
            .Select(m => new ChatHistoryItem(m.Role, m.Content))
            .ToList();

        var userMessage = new ChatMessage
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            Role = "user",
            Content = message
        };
        context.ChatMessages.Add(userMessage);

        if (previousMessages.Count == 0)
        {
            conversation.Title = message.Length > 60
                ? message[..60]
                : message;
        }
        conversation.UpdatedAt = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        //Generate the answer
        var answer = await questionAnsweringService.AnswerAsync(
            message,
            history,
            cancellationToken);

        var assistantMessage = new ChatMessage
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            Role = "assistant",
            Content = answer.Answer,
            Sources = JsonSerializer.Serialize(answer.Sources)
        };
        context.ChatMessages.Add(assistantMessage);

        conversation.UpdatedAt = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        var response = new SendMessageResponse(
            ToResponse(userMessage),
            ToResponse(assistantMessage));
        
        return TypedResults.Ok(response);
    }

    private static ChatMessageResponse ToResponse(ChatMessage message)
    {
        return new ChatMessageResponse(
            Id: message.Id,
            Role: message.Role,
            Content: message.Content,
            Sources: message.Sources is null
                ? null
                : JsonSerializer.Deserialize<List<SourceReference>>(message.Sources),
            CreatedAt: message.CreatedAt);
    }
}


