namespace ChatDocs.Api.Infrastructure.FileStorage;

public interface IFileStorage
{
    Task<string> SaveAsync(
        IFormFile file,
        Guid documentId,
        CancellationToken ct);

    Task DeleteAsync(
        string path,
        CancellationToken ct);
    
    Task<Stream?> GetAsync(
        string storageKey,
        CancellationToken ct);
}
