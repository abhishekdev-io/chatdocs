namespace ChatDocs.Api.Features.Ingestion;

public record ChunkData(int PageNumber, int ChunkIndex, string Content);
public class TextChunker
{
    private const int ChunkSize = 2000;
    private const int Overlap = 300;

    public List<ChunkData> CreateChunks(
        IEnumerable<ExtractedPage> pages)
    {
        var chunks = new List<ChunkData>();

        int chunkIndex = 0;

        foreach (var page in pages)
        {
            string text = page.PageText;

            for (int start = 0;
                 start < text.Length;)
            {
                int length = Math.Min(
                    ChunkSize,
                    text.Length - start
                );

                string content = text
                    .Substring(start, length)
                    .Trim();

                if (!string.IsNullOrWhiteSpace(content))
                {
                    chunks.Add(new ChunkData(
                        page.PageNumber,
                        chunkIndex++,
                        content
                    ));
                }

                if (start + length >= text.Length)
                    break;

                start += ChunkSize - Overlap;
            }
        }

        return chunks;
    }
}
