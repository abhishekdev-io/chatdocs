namespace ChatDocs.Api.Infrastructure.FileStorage;

public class LocalFileStorage : IFileStorage
{
    private readonly string _storagePath;
    private ILogger<LocalFileStorage> _logger;

    public LocalFileStorage(
        IConfiguration config,
        ILogger<LocalFileStorage> logger,
        IWebHostEnvironment env)
    {
        var relativePath =
            config["FileStorage:DocumentPath"]
            ?? "Storage/Documents";

        _storagePath = Path.Combine(
            env.ContentRootPath,
            relativePath);
        
        _logger = logger;
    }

    public Task DeleteAsync(string path, CancellationToken ct)
    {
        var fullPath = ResolvePath(path);

        if (File.Exists(fullPath))
            File.Delete(fullPath);
        
        _logger.LogInformation("File deleted from local storage");

        return Task.CompletedTask;
    }

    public Task<Stream?> GetAsync(string storageKey, CancellationToken ct)
    {
        var fullPath = ResolvePath(storageKey);

        if (!File.Exists(fullPath))
            return Task.FromResult<Stream?>(null);

        Stream stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            FileOptions.Asynchronous);

        return Task.FromResult<Stream?>(stream);
    }

    public async Task<string> SaveAsync(IFormFile file, Guid documentId, CancellationToken ct)
    {
        Directory.CreateDirectory(_storagePath);

        var filePath = Path.Combine(
            _storagePath,
            $"{documentId}.pdf");

        await using var stream = new FileStream(
            filePath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            FileOptions.Asynchronous);

        await file.CopyToAsync(stream, ct);

        return filePath;
    }

    private string ResolvePath(string key)
    {
        var root = Path.GetFullPath(_storagePath);
        var fullPath = Path.GetFullPath(Path.Combine(root, key));

        if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar))
            throw new InvalidOperationException("Invalid storage path.");

        return fullPath;
    }
}
