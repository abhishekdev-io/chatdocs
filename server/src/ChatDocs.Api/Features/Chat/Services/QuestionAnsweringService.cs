using System.Diagnostics;
using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Features.Chat.Services.Dto;
using ChatDocs.Api.Infrastructure.AI.LLMServices;
using ChatDocs.Api.Infrastructure.AI.Reranking;

namespace ChatDocs.Api.Features.Chat.Services;

public class QuestionAnsweringService(
    ILlmService llm,
    ChunkRetriever chunkRetriever,
    ICurrentUser currentUser,
    IReranker reranker,
    IConfiguration configuration,
    ILogger<QuestionAnsweringService> logger
) : IQuestionAnsweringService
{
    private readonly float _minimumRelevanceScore = configuration.GetValue<float>("Cohere:MinimumRelevanceScore");

    public async Task<AskQuestionResponse> AnswerAsync(
        string question, 
        IReadOnlyList<ChatHistoryItem>? history, 
        CancellationToken ct)
    {
        var totalTimer = Stopwatch.StartNew();

        var userId = currentUser.UserId;
        var isAdmin = currentUser.IsInRole("Admin");
        var historyCount = history?.Count ?? 0;

        logger.LogInformation(
            "Starting question answering. UserId: {UserId}, " +
            "IsAdmin: {IsAdmin}, HistoryMessages: {HistoryCount}",
            userId,
            isAdmin,
            historyCount);

        try
        {
            var embeddingTimer = Stopwatch.StartNew();

            logger.LogInformation(
                "Generating question embedding for user {UserId}",
                userId);

            var embedding = await llm.EmbedQuestionAsync(question, ct);

            logger.LogInformation(
                "Question embedding generated for user {UserId}. " +
                "Dimensions: {Dimensions}, Duration: {DurationMs}ms",
                userId,
                embedding.Length,
                embeddingTimer.ElapsedMilliseconds);

            var retrievalTimer = Stopwatch.StartNew();

            logger.LogInformation(
                "Starting hybrid retrieval for user {UserId}",
                userId);

            var candidates = await chunkRetriever.RetrieveAsync(
                userId,
                isAdmin,
                question,
                embedding,
                20,
                ct);

            logger.LogInformation(
                "Hybrid retrieval completed for user {UserId}. " +
                "Candidates: {CandidateCount}, Duration: {DurationMs}ms",
                userId,
                candidates.Count,
                retrievalTimer.ElapsedMilliseconds);

            if (candidates.Count == 0)
            {
                logger.LogWarning(
                    "No retrieval candidates found for user {UserId}",
                    userId);

                return new AskQuestionResponse(
                    "I couldn't find relevant information in the documents you have access to.",
                    []);
            }

            var rerankTimer = Stopwatch.StartNew();

            logger.LogInformation(
                "Starting Cohere reranking for user {UserId}. " +
                "CandidateCount: {CandidateCount}",
                userId,
                candidates.Count);

            var rankedChunks = await reranker.RerankAsync(
                question,
                candidates,
                6,
                ct);

            logger.LogInformation(
                "Cohere reranking completed for user {UserId}. " +
                "RankedChunks: {RankedCount}, Duration: {DurationMs}ms",
                userId,
                rankedChunks.Count,
                rerankTimer.ElapsedMilliseconds);

            var relevantChunks = rankedChunks
                .Where(x => x.RelevanceScore >= _minimumRelevanceScore)
                .ToList();

            logger.LogInformation(
                "Relevance filtering completed for user {UserId}. " +
                "MinimumScore: {MinimumScore}, RelevantChunks: {RelevantCount}, " +
                "FilteredOut: {FilteredCount}",
                userId,
                _minimumRelevanceScore,
                relevantChunks.Count,
                rankedChunks.Count - relevantChunks.Count);

            if (relevantChunks.Count == 0)
            {
                logger.LogWarning(
                    "No chunks passed the relevance threshold for user {UserId}. " +
                    "RankedChunks: {RankedCount}, MinimumScore: {MinimumScore}",
                    userId,
                    rankedChunks.Count,
                    _minimumRelevanceScore);

                return new AskQuestionResponse(
                    "I couldn't find relevant information in the documents you have access to.",
                    []);
            }

            var contextTimer = Stopwatch.StartNew();

            var pages = relevantChunks
                .GroupBy(x => new
                {
                    x.Chunk.DocumentId,
                    x.Chunk.DocumentTitle,
                    x.Chunk.PageNumber
                })
                .Select((g, i) => new
                {
                    Number = i + 1,
                    g.Key.DocumentId,
                    g.Key.DocumentTitle,
                    g.Key.PageNumber,
                    Content = string.Join(
                        "\n",
                        g.Select(x => x.Chunk.Content))
                })
                .ToList();

            var context = string.Join(
                "\n\n",
                pages.Select(p => $"""
                    [Source {p.Number}]
                    Document: {p.DocumentTitle}
                    Page: {p.PageNumber}
                    Content: {p.Content}
                    """));

            var historyText = history is { Count: > 0 }
                ? string.Join(
                    "\n",
                    history.Select(m => $"{m.Role}: {m.Content}"))
                : "No previous conversation.";

            logger.LogInformation(
                "Context construction completed for user {UserId}. " +
                "RelevantChunks: {RelevantChunkCount}, " +
                "Sources: {SourceCount}, Duration: {DurationMs}ms",
                userId,
                relevantChunks.Count,
                pages.Count,
                contextTimer.ElapsedMilliseconds);

            const string systemPrompt = """
                You are ChatDoc, a company knowledge assistant.

                Answer the user's question using the provided document context.

                Rules:
                - Use conversation history only to understand the context
                of the user's current question.
                - Use document context as the source of factual answers.
                - Do not use outside knowledge.
                - Do not invent facts.
                - If the documents do not contain the answer,
                clearly say that you couldn't find the information.
                - Cite sources using their identifiers, such as [Source 1].
                """;

            var prompt = $"""
                Previous conversation:
                {historyText}

                Document context:
                {context}

                Current question:
                {question}
                """;

            var generationTimer = Stopwatch.StartNew();

            logger.LogInformation(
                "Starting LLM response generation for user {UserId}. " +
                "Sources: {SourceCount}",
                userId,
                pages.Count);

            var answer = await llm.GenerateResponseAsync(
                systemPrompt,
                prompt,
                ct);

            logger.LogInformation(
                "LLM response generation completed for user {UserId}. " +
                "Duration: {DurationMs}ms",
                userId,
                generationTimer.ElapsedMilliseconds);

            var sources = pages
                .Select(p => new SourceReference(
                    p.Number,
                    p.DocumentId,
                    p.DocumentTitle,
                    p.PageNumber))
                .ToList();

            totalTimer.Stop();

            logger.LogInformation(
                "Question answering completed successfully for user {UserId}. " +
                "Sources: {SourceCount}, TotalDuration: {DurationMs}ms",
                userId,
                sources.Count,
                totalTimer.ElapsedMilliseconds);

            return new AskQuestionResponse(answer, sources);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            logger.LogWarning(
                "Question answering cancelled for user {UserId}. " +
                "Duration: {DurationMs}ms",
                userId,
                totalTimer.ElapsedMilliseconds);

            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Question answering failed for user {UserId}. " +
                "Duration: {DurationMs}ms",
                userId,
                totalTimer.ElapsedMilliseconds);

            throw;
        }
    }
}
