using ChatDocs.Api.Features.Chat.Services;

namespace ChatDocs.Api.Infrastructure.AI.Reranking;

public class CohereReranker(
    HttpClient httpClient,
    IConfiguration configuration) : IReranker
{
    private readonly string _model =
        configuration["Cohere:Model"]
        ?? "rerank-v5.0-fast";

    public async Task<List<RankedChunk>> RerankAsync(
        string query,
        IReadOnlyList<HybridSearchRow> chunks,
        int topN,
        CancellationToken ct)
    {
        if (chunks.Count == 0)
            return [];

        var request = new CohereRerankRequest(
            _model,
            query,
            [.. chunks.Select(x => x.Content)],
            Math.Min(topN, chunks.Count)
        );

        using var response = await httpClient.PostAsJsonAsync(
            "v2/rerank",
            request,
            ct);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<CohereRerankResponse>(
                cancellationToken: ct);

        if (result?.Results is null)
        {
            throw new InvalidOperationException(
                "Cohere returned an invalid reranking response.");
        }

        return [.. result.Results
            .Where(x => x.Index >= 0 && x.Index < chunks.Count)
            .Select(x => new RankedChunk(
                chunks[x.Index],
                x.RelevanceScore))];
    }
} 