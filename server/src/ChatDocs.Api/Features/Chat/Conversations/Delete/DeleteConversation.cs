using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Chat.Conversations.Delete;

public static class DeleteConversation
{
    public static void MapEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapDelete("/chat/conversations/{id:guid}",Handle)
            .RequireAuthorization()
            .WithName("DeleteConversation")
            .WithTags("Chat");
    }

    private static async Task<IResult> Handle(
        [FromRoute] Guid id,
        AppDbContext context,
        ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        var conversation = await context.Conversations
            .FirstOrDefaultAsync(
                c => c.Id == id
                    && c.UserId == currentUser.UserId,
                cancellationToken);

        if (conversation is null)
            return Results.NotFound("conversation not found");

        context.Conversations.Remove(conversation);
        await context.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }
}
 