using ChatDocs.Api.Domain.Enums;
using ChatDocs.Api.Infrastructure.Persistence;
using ChatDocs.Api.Infrastructure.FileStorage;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Documents.Delete;

public class DocumentDeletionService(
    AppDbContext context,
    IFileStorage fileStorage,
    ILogger<DocumentDeletionService> logger)
{
    public async Task ExecuteAsync(
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var document = await context.Documents
            .FirstOrDefaultAsync(
                x => x.Id == documentId,
                cancellationToken);

        if (document is null)
            return;

        if (document.Status != DocumentStatus.Deleting)
            return;

        await fileStorage.DeleteAsync(
            document.StoragePath,
            cancellationToken);

        await using var transaction =
            await context.Database.BeginTransactionAsync(
                cancellationToken);

        var currentDocument = await context.Documents
            .FirstOrDefaultAsync(
                x => x.Id == documentId,
                cancellationToken);

        if (currentDocument is null)
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        if (currentDocument.Status != DocumentStatus.Deleting)
        {
            await transaction.RollbackAsync(cancellationToken);
            return;
        }

        var chunks = await context.Chunks
            .Where(x => x.DocumentId == documentId)
            .ToListAsync(cancellationToken);

        context.Chunks.RemoveRange(chunks);
        context.Documents.Remove(currentDocument);

        await context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Document {DocumentId} deleted successfully",
            documentId);
    }
}
