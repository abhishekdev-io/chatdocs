using ChatDocs.Api.Domain.Entities;
using ChatDocs.Api.Domain.Enums;
using ChatDocs.Api.Infrastructure.AI.LLMServices;
using ChatDocs.Api.Infrastructure.Persistence;
using ChatDocs.Api.Features.Ingestion.config;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector;
using ChatDocs.Api.Infrastructure.Realtime;
using System.Diagnostics;

namespace ChatDocs.Api.Features.Ingestion;

public class IngestionService(AppDbContext context,
    PdfExtractionService extractor, 
    TextChunker chunker, 
    DocumentStatusNotifier notifier,
    ILlmService llm, 
    IOptions<IngestionOption> options,
    ILogger<IngestionService> logger
    )
{
    private readonly IngestionOption settings = options.Value;

    public async Task IngestDocumentAsync(
        Guid documentId,
        CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation(
            "Starting ingestion for document {DocumentId}",
            documentId);

        var document = await context.Documents
            .FirstOrDefaultAsync(d => d.Id == documentId, ct)
            ?? throw new InvalidOperationException($"Document {documentId} not found.");

        try
        {
            document.Status = DocumentStatus.Processing;
            await context.SaveChangesAsync(ct);

            logger.LogInformation(
                "Document {DocumentId} status changed to Processing",
                documentId);

            await notifier.NotifyAsync(
                documentId,
                document.Status.ToString(),
                ct);
            
            logger.LogInformation(
                "Starting PDF extraction for document {DocumentId}",
                documentId);
            var extractionTimer = Stopwatch.StartNew();

            var (pageCount, pages) = await extractor.Extract(document.StoragePath, ct);

            extractionTimer.Stop();
            logger.LogInformation(
                "PDF extraction completed for document {DocumentId}. " +
                "Pages: {PageCount}, Duration: {DurationMs}ms",
                documentId,
                pageCount,
                extractionTimer.ElapsedMilliseconds);
            
            logger.LogInformation(
            "Starting text chunking for document {DocumentId}",
            documentId);

            var chunks = chunker
                .CreateChunks(pages)
                .ToList();
            
            logger.LogInformation(
                "Text chunking completed for document {DocumentId}. " +
                "ChunkCount: {ChunkCount}",
                documentId,
                chunks.Count);

            if (chunks.Count == 0)
            {
                logger.LogWarning(
                    "No text extracted from document {DocumentId}",
                    documentId);

                throw new InvalidOperationException("No text could be extracted from the document.");
            }

            var newChunks = new List<DocumentChunk>();

            var totalBatches = (int)Math.Ceiling(
            (double)chunks.Count / settings.EmbeddingBatchSize);

            var batchNumber = 0;

            logger.LogInformation(
                "Starting embedding generation for document {DocumentId}. " +
                "Chunks: {ChunkCount}, BatchSize: {BatchSize}, TotalBatches: {TotalBatches}",
                documentId,
                chunks.Count,
                settings.EmbeddingBatchSize,
                totalBatches);

            foreach (var batch in chunks.Chunk(settings.EmbeddingBatchSize))
            {
                ct.ThrowIfCancellationRequested();

                batchNumber++;

                var batchTimer = Stopwatch.StartNew();

                logger.LogInformation(
                    "Generating embeddings for document {DocumentId}. " +
                    "Batch {BatchNumber}/{TotalBatches}, BatchSize: {BatchSize}",
                    documentId,
                    batchNumber,
                    totalBatches,
                    batch.Length);
                

                var contents = batch
                    .Select(c => c.Content)
                    .ToArray();

                var vectors = await llm.EmbedDocumentsAsync(
                    document.Title,
                    contents,
                    ct);

                if (vectors.Count != batch.Length)
                {
                    logger.LogError(
                        "Embedding count mismatch for document {DocumentId}. " +
                        "Expected: {ExpectedCount}, Actual: {ActualCount}",
                        documentId,
                        batch.Length,
                        vectors.Count);

                    throw new InvalidOperationException("Embedding count does not match chunk count.");
                }

                newChunks.AddRange(
                    batch.Select((c, i) => new DocumentChunk
                    {
                        DocumentId = documentId,
                        ChunkIndex = c.ChunkIndex,
                        Content = c.Content,
                        PageNumber = c.PageNumber,
                        Embedding = new Vector(vectors[i])
                    }));

                    logger.LogInformation(
                        "Embedding batch completed for document {DocumentId}. " +
                        "Batch: {BatchNumber}/{TotalBatches}, Duration: {DurationMs}ms",
                        documentId,
                        batchNumber,
                        totalBatches,
                        batchTimer.ElapsedMilliseconds);
            }

            logger.LogInformation(
                "All embeddings generated for document {DocumentId}. " +
                "TotalChunks: {ChunkCount}",
                documentId,
                newChunks.Count);
            
            logger.LogInformation(
                "Starting database persistence for document {DocumentId}",
                documentId);

            await using var transaction =
                await context.Database.BeginTransactionAsync(ct);
            
            var currentDocument = await context.Documents
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == documentId,
                    ct);

            if (currentDocument is null ||
                currentDocument.Status == DocumentStatus.Deleting)
            {
                logger.LogWarning(
                    "Ingestion skipped for document {DocumentId}. " +
                    "Document no longer exists or is being deleted.",
                    documentId);

                await transaction.RollbackAsync(ct);
                return;
            }

            var deletedChunks = await context.Chunks
                .Where(c => c.DocumentId == documentId)
                .ExecuteDeleteAsync(ct);
            
            logger.LogInformation(
                "Deleted {DeletedChunkCount} existing chunks for document {DocumentId}",
                deletedChunks,
                documentId);

            context.Chunks.AddRange(newChunks);

            document.PageCount = pageCount;
            document.Status = DocumentStatus.Ready;

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
             
            stopwatch.Stop();

            logger.LogInformation(
                "Document {DocumentId} successfully indexed. " +
                "Pages: {PageCount}, Chunks: {ChunkCount}, " +
                "Duration: {DurationMs}ms, Status: {Status}",
                documentId,
                pageCount,
                newChunks.Count,
                stopwatch.ElapsedMilliseconds,
                document.Status);
            
            await notifier.NotifyAsync(
                documentId,
                document.Status.ToString(),
                ct);
        }
        catch (OperationCanceledException) when (
            ct.IsCancellationRequested)
        {
            logger.LogWarning(
                "Ingestion cancelled for document {DocumentId}",
                documentId);

            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Ingestion failed for document {DocumentId}. " +
                "Duration: {DurationMs}ms",
                documentId,
                stopwatch.ElapsedMilliseconds);
                    
            throw;
        }
    }
}

