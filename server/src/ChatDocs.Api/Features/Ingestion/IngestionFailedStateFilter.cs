using Hangfire;
using Hangfire.States;
using Hangfire.Storage;

namespace ChatDocs.Api.Features.Ingestion;

public class IngestionFailedStateFilter(
    IServiceScopeFactory scopeFactory,
    ILogger<IngestionFailedStateFilter> logger)
    : IApplyStateFilter
{
    public void OnStateApplied(
        ApplyStateContext context,
        IWriteOnlyTransaction transaction)
    {
        if (context.NewState is not FailedState)
            return;

        var job = context.BackgroundJob.Job;

        if (job.Type != typeof(IngestionService) ||
            job.Method.Name != nameof(IngestionService.IngestDocumentAsync))
            return;

        if (job.Args.Count == 0 ||
            job.Args[0] is not Guid documentId)
            return;
        
        using var scope = scopeFactory.CreateScope();
        var backgroundJobClient = scope.ServiceProvider
            .GetRequiredService<IBackgroundJobClient>();

        backgroundJobClient.Enqueue<IngestionFailedStateFilterHandler>(
            handler => handler.HandleAsync(
                documentId,
                CancellationToken.None));

        logger.LogWarning(
            "Failure handler enqueued for document {DocumentId}.",
            documentId);
    }

    public void OnStateUnapplied(
        ApplyStateContext context,
        IWriteOnlyTransaction transaction)
    {
    }
}