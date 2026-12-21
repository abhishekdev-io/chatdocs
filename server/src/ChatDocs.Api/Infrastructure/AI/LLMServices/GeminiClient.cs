using Microsoft.Extensions.AI;

namespace ChatDocs.Api.Infrastructure.AI.LLMServices;

public class GeminiClient(
    IChatClient chatClient,
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
    IConfiguration config) : ILlmService
{
    private readonly int _embeddingDimensions = int.Parse(
        config["Gemini:EmbeddingDimensions"] ?? "768");

    // Single document embedding
    public async Task<float[]> EmbedDocumentAsync(
        string title,
        string text,
        CancellationToken ct)
    {
        var input = FormatDocument(title, text);

        var embedding = await embeddingGenerator.GenerateAsync(
            input,
            cancellationToken: ct);

        return ValidateEmbedding(embedding.Vector.ToArray());
    }

    // Question embedding
    public async Task<float[]> EmbedQuestionAsync(
        string question,
        CancellationToken ct)
    {
        var input =
            $"task: question answering | query: {question}";

        var embedding = await embeddingGenerator.GenerateAsync(
            input,
            cancellationToken: ct);

        return ValidateEmbedding(embedding.Vector.ToArray());
    }

    // Batch document embeddings
    public async Task<List<float[]>> EmbedDocumentsAsync(
        string title,
        IReadOnlyList<string> texts,
        CancellationToken ct)
    {
        if (texts.Count == 0)
            return [];

        var inputs = texts
            .Select(text => FormatDocument(title, text))
            .ToArray();

        var embeddings = await embeddingGenerator.GenerateAsync(
            inputs,
            cancellationToken: ct);

        if (embeddings.Count != texts.Count)
        {
            throw new InvalidOperationException(
                "Embedding count does not match input count.");
        }

        return [.. embeddings.Select(e => ValidateEmbedding(e.Vector.ToArray()))];
    }

    // Chat generation
    public async Task<string> GenerateResponseAsync(
        string system,
        string prompt,
        CancellationToken ct)
    {
        var messages = new[]
        {
            new ChatMessage(ChatRole.System, system),
            new ChatMessage(ChatRole.User, prompt)
        };

        var response = await chatClient.GetResponseAsync(
            messages,
            cancellationToken: ct);

        var result = response.Text;

        if (string.IsNullOrWhiteSpace(result))
        {
            throw new InvalidOperationException(
                "Gemini returned an empty response.");
        }

        return result;
    }

    // Document formatting
    private static string FormatDocument(
        string title,
        string text)
    {
        var documentTitle = string.IsNullOrWhiteSpace(title)
            ? "none"
            : title;

        return $"title: {documentTitle} | text: {text}";
    }

    // Embedding validation
    private float[] ValidateEmbedding(float[] vector)
    {
        if (vector.Length != _embeddingDimensions)
        {
            throw new InvalidOperationException(
                $"Expected {_embeddingDimensions} dimensions, " +
                $"but received {vector.Length}.");
        }

        return vector;
    }
}