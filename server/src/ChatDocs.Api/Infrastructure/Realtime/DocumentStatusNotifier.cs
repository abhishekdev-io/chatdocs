using Microsoft.AspNetCore.SignalR;

namespace ChatDocs.Api.Infrastructure.Realtime;

public sealed record DocumentStatusUpdate(
    Guid DocumentId,
    string Status
);

public sealed class DocumentStatusNotifier(
    IHubContext<DocumentStatusHub> hubContext)
{
    public async Task NotifyAsync(
        Guid documentId,
        string status,
        CancellationToken ct = default)
    {
        var update = new DocumentStatusUpdate(
            documentId,
            status);

        await hubContext.Clients
            .Group($"document:{documentId}")
            .SendAsync(
                "DocumentStatusChanged",
                update,
                ct);
    }
}