namespace ChatDocs.Api.Infrastructure.AI.LLMServices;

public interface ILlmService
{
    Task<float[]> EmbedDocumentAsync(string title, string text, CancellationToken ct);
    Task<List<float[]>> EmbedDocumentsAsync(string title, IReadOnlyList<string> texts, CancellationToken ct);
    Task<float[]> EmbedQuestionAsync(string question, CancellationToken ct);
    Task<string> GenerateResponseAsync(string system, string prompt, CancellationToken ct);
}
