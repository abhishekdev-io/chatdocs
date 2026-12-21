using ChatDocs.Api.Features.Chat.Services;

namespace ChatDocs.Api.Infrastructure.AI.Reranking;

public interface IReranker
{
    Task<List<RankedChunk>> RerankAsync(
        string query,
        IReadOnlyList<HybridSearchRow> chunks,
        int topN,
        CancellationToken ct);
}

public sealed record RankedChunk(
    HybridSearchRow Chunk,
    double RelevanceScore
);
