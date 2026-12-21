using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Infrastructure.Realtime;

public sealed class DocumentStatusHub(AppDbContext context,
   ICurrentUser currentUser) : Hub
{
    public async Task SubscribeToDocument(Guid documentId)
    {
        var isAdmin = currentUser.IsInRole("Admin");

        var hasAccess = isAdmin ||
            await context.TeamDocuments
                .AnyAsync(td =>
                    td.DocumentId == documentId &&
                    context.TeamUsers.Any(tu =>
                        tu.TeamId == td.TeamId &&
                        tu.UserId == currentUser.UserId));

        if (!hasAccess)
            throw new HubException("Access denied.");

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            $"document:{documentId}");
    }

    public async Task UnsubscribeFromDocument(Guid documentId)
    {
        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            $"document:{documentId}");
    }
}
