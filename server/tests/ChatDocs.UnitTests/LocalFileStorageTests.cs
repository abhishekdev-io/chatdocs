using System.Text;
using ChatDocs.Api.Infrastructure.FileStorage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace ChatDocs.UnitTests;

public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"chatdocs-storage-tests-{Guid.NewGuid():N}");
    private readonly LocalFileStorage _storage;

    public LocalFileStorageTests()
    {
        Directory.CreateDirectory(_tempRoot);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["FileStorage:DocumentPath"] = "docs"
            })
            .Build();

        var env = Substitute.For<IWebHostEnvironment>();
        env.ContentRootPath.Returns(_tempRoot);

        var logger = Substitute.For<ILogger<LocalFileStorage>>();

        _storage = new LocalFileStorage(config, logger, env);
    }

    [Fact]
    public async Task SaveGetAndDelete_RoundTripsFileContent()
    {
        var documentId = Guid.NewGuid();
        var content = Encoding.UTF8.GetBytes("%PDF-1.4 test content");
        var formFile = CreateFormFile(content, "sample.pdf");

        var savedPath = await _storage.SaveAsync(formFile, documentId, CancellationToken.None);
        Assert.True(File.Exists(savedPath));

        await using (var readStream = await _storage.GetAsync($"{documentId}.pdf", CancellationToken.None))
        {
            Assert.NotNull(readStream);
            using var ms = new MemoryStream();
            await readStream.CopyToAsync(ms);
            Assert.Equal(content, ms.ToArray());
        }

        await _storage.DeleteAsync($"{documentId}.pdf", CancellationToken.None);
        Assert.False(File.Exists(savedPath));
    }

    [Fact]
    public async Task GetAsync_ReturnsNull_WhenFileDoesNotExist()
    {
        var stream = await _storage.GetAsync("missing.pdf", CancellationToken.None);

        Assert.Null(stream);
    }

    [Fact]
    public async Task GetAsync_ThrowsInvalidOperationException_OnPathTraversal()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _storage.GetAsync("../outside.pdf", CancellationToken.None));
    }

    private static IFormFile CreateFormFile(byte[] content, string fileName)
    {
        var stream = new MemoryStream(content);
        return new FormFile(stream, 0, content.Length, "file", fileName);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
            Directory.Delete(_tempRoot, recursive: true);
    }
}
