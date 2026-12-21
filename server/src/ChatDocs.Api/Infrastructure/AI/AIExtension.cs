using ChatDocs.Api.Infrastructure.AI.Reranking;
using Google.GenAI;
using Microsoft.Extensions.AI;

namespace ChatDocs.Api.Infrastructure.AI;

public static class AIExtensions
{
    public static IServiceCollection RegisterExternalServices(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        var apiKey = configuration["Gemini:ApiKey"]
            ?? throw new InvalidOperationException("Gemini:ApiKey is missing");

        var chatModel = configuration["Gemini:ChatModel"]
            ?? throw new InvalidOperationException("Gemini:ChatModel is missing");

        var embeddingModel = configuration["Gemini:EmbeddingModel"]
            ?? throw new InvalidOperationException("Gemini:EmbeddingModel is missing");

        var dimensions = int.Parse(
            configuration["Gemini:EmbeddingDimensions"] ?? "768");
            
        var gemini = new Client(apiKey: apiKey);
        services.AddSingleton(gemini.AsIChatClient(chatModel));
        services.AddSingleton(gemini.AsIEmbeddingGenerator(embeddingModel, dimensions));

        //cohere configuration
        var cohereKey =
            configuration["Cohere:ApiKey"]
            ?? throw new InvalidOperationException(
                "Cohere API key is missing.");

        services.AddHttpClient<IReranker, CohereReranker>(
            client =>
            {
                client.BaseAddress = new Uri(
                    configuration["Cohere:BaseUrl"]
                    ?? "https://api.cohere.com/");

                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers
                        .AuthenticationHeaderValue(
                            "Bearer",
                            cohereKey);
            });
        
        return services;

    }
}
