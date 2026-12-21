using ChatDocs.Api.Domain.Enums;
using ChatDocs.Api.Infrastructure.BackgroundJob.Jobs;
using ChatDocs.Api.Infrastructure.Persistence;
using ChatDocs.Api.Infrastructure.Realtime;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Documents.Delete;


public static class DeleteDocument
{
    public static IEndpointRouteBuilder MapEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapDelete("/documents/delete/{documentId:guid}", Handle)
            .WithTags("Documents")
            .RequireAuthorization(policy =>
                policy.RequireRole("Admin"))
            .Produces(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status404NotFound);

        return app;
    }

    public static async Task<IResult> Handle(
        Guid documentId,
        AppDbContext context,
        DocumentStatusNotifier notifier,
        CancellationToken ct
    )
    {
        var document = await context.Documents
            .FirstOrDefaultAsync(
                x => x.Id == documentId,
                ct);

        if (document is null)
        {
            return Results.NotFound();
        }

        if (document.Status == DocumentStatus.Deleting)
        {
            return Results.Accepted();
        }

        document.Status = DocumentStatus.Deleting;
        await context.SaveChangesAsync(ct);

        await notifier.NotifyAsync(
            documentId,
            document.Status.ToString(),
            ct);

        BackgroundJob.Enqueue<DeletionBackgroundJob>(
            job => job.ExecuteAsync(
                documentId,
                CancellationToken.None));

        return Results.Accepted();
    }
}
 