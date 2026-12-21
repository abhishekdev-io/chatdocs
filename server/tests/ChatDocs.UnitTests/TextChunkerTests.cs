using ChatDocs.Api.Features.Ingestion;

namespace ChatDocs.UnitTests;

public class TextChunkerTests
{
    private readonly TextChunker _chunker = new();

    [Fact]
    public void CreateChunks_ReturnsEmpty_WhenPagesAreEmpty()
    {
        var result = _chunker.CreateChunks([]);

        Assert.Empty(result);
    }

    [Fact]
    public void CreateChunks_SkipsWhitespaceOnlyPages()
    {
        var pages = new[]
        {
            new ExtractedPage(1, "   \t\r\n  "),
            new ExtractedPage(2, "Valid content")
        };

        var result = _chunker.CreateChunks(pages);

        var chunk = Assert.Single(result);
        Assert.Equal(2, chunk.PageNumber);
        Assert.Equal(0, chunk.ChunkIndex);
        Assert.Equal("Valid content", chunk.Content);
    }

    [Fact]
    public void CreateChunks_CreatesSingleChunk_WhenTextFitsWithinChunkSize()
    {
        var text = new string('a', 500);
        var result = _chunker.CreateChunks([new ExtractedPage(1, text)]);

        var chunk = Assert.Single(result);
        Assert.Equal(1, chunk.PageNumber);
        Assert.Equal(0, chunk.ChunkIndex);
        Assert.Equal(text, chunk.Content);
    }

    [Fact]
    public void CreateChunks_SplitsLongTextWithOverlap()
    {
        // ChunkSize = 2000, Overlap = 300 => stride = 1700
        var prefix = new string('A', 1700);
        var overlap = new string('B', 300);
        var tail = new string('C', 200);
        var text = prefix + overlap + tail; // 2200 chars

        var result = _chunker.CreateChunks([new ExtractedPage(1, text)]);

        Assert.Equal(2, result.Count);
        Assert.Equal(0, result[0].ChunkIndex);
        Assert.Equal(1, result[1].ChunkIndex);
        Assert.Equal(2000, result[0].Content.Length);
        Assert.Equal(500, result[1].Content.Length);
        Assert.EndsWith(overlap, result[0].Content);
        Assert.StartsWith(overlap, result[1].Content);
        Assert.EndsWith(tail, result[1].Content);
    }

    [Fact]
    public void CreateChunks_MaintainsSequentialChunkIndexAcrossPages()
    {
        var pages = new[]
        {
            new ExtractedPage(1, new string('x', 2100)),
            new ExtractedPage(2, "Second page text")
        };

        var result = _chunker.CreateChunks(pages);

        Assert.Equal(3, result.Count);
        Assert.Equal([0, 1, 2], [.. result.Select(c => c.ChunkIndex)]);
        Assert.Equal([1, 1, 2], [.. result.Select(c => c.PageNumber)]);
    }
}
