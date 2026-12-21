using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Domain.Entities;
using ChatDocs.Api.Infrastructure.Persistence;

namespace ChatDocs.Api.Features.Chat.Conversations.Create;

public static class CreateConversation
{
    public static void MapEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapPost("/chat/conversations", Handle)
            .RequireAuthorization()
            .WithName("CreateConversation")
            .WithTags("Chat");
    }

    private static async Task<IResult> Handle(
        AppDbContext context,
        ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var title =  "New Chat";

        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = title,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.Conversations.Add(conversation);

        await context.SaveChangesAsync(cancellationToken);

        var response = new CreateConversationResponse(
            conversation.Id,
            conversation.Title,
            conversation.CreatedAt
        );

        return Results.Created(
            $"/api/v1/chat/conversations/{conversation.Id}",
            response
        );
    }
}
 