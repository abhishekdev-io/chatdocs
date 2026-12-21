using System.Security.Cryptography;
using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Common.Validation;
using ChatDocs.Api.Domain.Entities;
using ChatDocs.Api.Domain.Enums;
using ChatDocs.Api.Infrastructure.BackgroundJob.Jobs;
using ChatDocs.Api.Infrastructure.Persistence;
using ChatDocs.Api.Infrastructure.Realtime;
using ChatDocs.Api.Infrastructure.FileStorage;
using Hangfire;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ChatDocs.Api.Features.Documents.Upload;

public static class UploadDocument
{
    public static IEndpointRouteBuilder MapEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapPost("/documents/upload", Handle)
            .WithTags("Documents")
            .RequireAuthorization(policy =>
                policy.RequireRole("Admin"))
            .DisableAntiforgery()
            .Produces(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .AddEndpointFilter<
                ValidationFilter<UploadDocumentCommand>>();

        return app;
    }
 
    private static async Task<IResult> Handle(
        [FromForm] UploadDocumentCommand request,
        AppDbContext context,
        IFileStorage fileStorage,
        IBackgroundJobClient jobClient,
        DocumentStatusNotifier notifier,
        ICurrentUser currentUser,
        ILoggerFactory loggerFactory,
        CancellationToken ct)
    {
        var logger = loggerFactory.CreateLogger("UploadDocument");

        var file = request.File;

        var documentId = Guid.NewGuid();

        string? filePath = null;
        bool documentSaved = false;

        await using var stream = file.OpenReadStream();

        var hash = Convert.ToHexString(
            await SHA256.HashDataAsync(stream, ct));


        var existingId = await context.Documents
            .Where(d => d.ContentHash == hash)
            .Select(d => (Guid?)d.Id)
            .FirstOrDefaultAsync(ct);

        if (existingId is not null)
        {
            return Results.Conflict(new
            {
                message = "This file is already uploaded.",
                documentId = existingId
            });
        }

        try
        {
            filePath = await fileStorage.SaveAsync(
                file,
                documentId,
                ct);

            var document = new Document
            {
                Id = documentId,
                Title = Path.GetFileNameWithoutExtension(
                    file.FileName),
                Description = request.Description,
                FileName = Path.GetFileName(file.FileName),
                ContentHash = hash,
                StoragePath = filePath,
                FileSize = file.Length,
                UploadedBy = currentUser.UserId,
                Status = DocumentStatus.Uploaded
            };

            context.Documents.Add(document);
            await context.SaveChangesAsync(ct);

            await notifier.NotifyAsync(
                documentId,
                document.Status.ToString(),
                ct);

            documentSaved = true;

            //Enqueue ingestion job
            string jobId;

            try
            {
                jobId = jobClient.Enqueue<IngestBackgroundJob>(
                    job => job.ExecuteAsync(
                        documentId,
                        CancellationToken.None));
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Failed to enqueue ingestion for {DocumentId}",
                    documentId);

                return Results.Problem(
                    title: "Document uploaded but processing could not be scheduled.",
                    detail: $"Document ID: {documentId}. Please retry processing.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            return Results.Accepted(
                $"/api/v1/documents/{documentId}",
                new
                {
                    documentId,
                    jobId,
                    status = DocumentStatus.Uploaded.ToString(),
                    message = "Document uploaded. Ingestion queued."
                });
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            if (!documentSaved && filePath is not null)
            {
                await fileStorage.DeleteAsync(
                    filePath,
                    CancellationToken.None);
            }

            return Results.Conflict(new
            {
                message = "This file is already uploaded."
            });
        }
        catch
        {
            if (!documentSaved && filePath is not null)
            {
                await fileStorage.DeleteAsync(
                    filePath,
                    CancellationToken.None);
            }

            throw;
        }
    }
}