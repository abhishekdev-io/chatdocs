using ChatDocs.Api.Features.Ingestion;
using Hangfire;

namespace ChatDocs.Api.Infrastructure.BackgroundJob.Jobs;

public class IngestBackgroundJob(
    IngestionService ingestionService,
    ILogger<IngestBackgroundJob> logger)
{
    [Queue("ingestion")]
    [AutomaticRetry(
        Attempts = 3,
        OnAttemptsExceeded = AttemptsExceededAction.Fail)]
    public async Task ExecuteAsync(
        Guid documentId,
        CancellationToken ct)
    {
        logger.LogInformation(
            "Starting ingestion for document {DocumentId}",
            documentId);

        await ingestionService.IngestDocumentAsync(
            documentId,
            ct);

        logger.LogInformation(
            "Completed ingestion for document {DocumentId}",
            documentId);
    }
}