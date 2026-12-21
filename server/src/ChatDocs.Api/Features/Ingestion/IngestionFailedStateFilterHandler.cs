using ChatDocs.Api.Domain.Enums;
using ChatDocs.Api.Infrastructure.Persistence;
using ChatDocs.Api.Infrastructure.Realtime;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Ingestion;

public class IngestionFailedStateFilterHandler(
    AppDbContext db,
    DocumentStatusNotifier notifier,
    ILogger<IngestionFailedStateFilterHandler> logger
)
{
    public async Task HandleAsync(
        Guid documentId,
        CancellationToken ct)
    {
        var updated = await db.Documents
            .Where(d =>
                d.Id == documentId &&
                d.Status != DocumentStatus.Failed)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    d => d.Status,
                    DocumentStatus.Failed),
                ct);

        if (updated == 0)
        {
            logger.LogWarning(
                "Document {DocumentId} not found during failure handling.",
                documentId);

            return;
        }

        await notifier.NotifyAsync(
            documentId,
            DocumentStatus.Failed.ToString(),
            ct);

        logger.LogWarning(
            "Document {DocumentId} marked as Failed.",
            documentId);
    }
}
