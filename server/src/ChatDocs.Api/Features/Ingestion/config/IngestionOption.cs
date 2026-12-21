namespace ChatDocs.Api.Features.Ingestion.config;

public class IngestionOption
{
    public const string SectionName = "Ingestion";
    public int WorkerCount { get; set; } = 1;
    public int EmbeddingBatchSize { get; set; } = 50;
}
