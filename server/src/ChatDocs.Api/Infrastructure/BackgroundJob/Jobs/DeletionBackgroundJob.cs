using ChatDocs.Api.Features.Documents.Delete;
using Hangfire;

namespace ChatDocs.Api.Infrastructure.BackgroundJob.Jobs;

public class DeletionBackgroundJob(
    DocumentDeletionService deletionService,
    ILogger<DeletionBackgroundJob> logger
)
{
    [Queue("deletion")]
    [AutomaticRetry(
        Attempts = 3,
        OnAttemptsExceeded = AttemptsExceededAction.Fail)]
    public async Task ExecuteAsync(
        Guid documentId,
        CancellationToken ct)
    {
        logger.LogInformation(
            "Starting deletion for document {DocumentId}",
            documentId);

        await deletionService.ExecuteAsync(
            documentId,
            ct);

        logger.LogInformation(
            "Completed deletion for document {DocumentId}",
            documentId);
    }
}
