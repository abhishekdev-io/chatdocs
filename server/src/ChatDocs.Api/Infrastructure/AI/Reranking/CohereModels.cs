using System.Text.Json.Serialization;

namespace ChatDocs.Api.Infrastructure.AI.Reranking;

public sealed record CohereRerankRequest(
    [property: JsonPropertyName("model")]
    string Model,

    [property: JsonPropertyName("query")]
    string Query,

    [property: JsonPropertyName("documents")]
    List<string> Documents,

    [property: JsonPropertyName("top_n")]
    int TopN
);

public sealed class CohereRerankResponse
{
    [JsonPropertyName("results")]
    public List<CohereRerankResult> Results { get; set; } = [];
}

public sealed class CohereRerankResult
{
    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("relevance_score")]
    public double RelevanceScore { get; set; }
}