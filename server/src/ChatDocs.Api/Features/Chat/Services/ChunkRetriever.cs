using ChatDocs.Api.Domain.Enums;
using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Pgvector;

namespace ChatDocs.Api.Features.Chat.Services;

public class ChunkRetriever(AppDbContext context)
{
    public async Task<List<HybridSearchRow>> RetrieveAsync(
        Guid userId,
        bool isAdmin,
        string query,
        float[] embedding,
        int limit,
        CancellationToken ct)
    {
        var vector = new Vector(embedding);

        var candidates = await context.Database
            .SqlQuery<HybridSearchRow>($"""
                WITH authorized_chunks AS NOT MATERIALIZED (
                    SELECT
                        c."Id",
                        c."DocumentId",
                        c."Content",
                        c."SearchVector",
                        c."Embedding",
                        d."Title" AS "DocumentTitle",
                        c."PageNumber"
                    FROM "Chunks" c
                    INNER JOIN "Documents" d
                        ON d."Id" = c."DocumentId"
                    WHERE d."Status" = {(int)DocumentStatus.Ready}
                        AND (
                            {isAdmin}
                            OR EXISTS (
                                SELECT 1
                                FROM "TeamDocuments" td
                                INNER JOIN "TeamUsers" tu
                                    ON tu."TeamId" = td."TeamId"
                                WHERE td."DocumentId" = d."Id"
                                    AND tu."UserId" = {userId}
                            )
                        )
                ),

                vector_results AS (
                    SELECT
                        "Id",
                        ROW_NUMBER() OVER (
                            ORDER BY "Embedding" <=> {vector}
                        ) AS search_rank
                    FROM authorized_chunks
                    WHERE "Embedding" IS NOT NULL
                    ORDER BY "Embedding" <=> {vector}
                    LIMIT 30
                ),

                keyword_results AS (
                    SELECT
                        "Id",
                        ROW_NUMBER() OVER (
                            ORDER BY ts_rank_cd(
                                "SearchVector",
                                plainto_tsquery(
                                    'english',
                                    {query}
                                )
                            ) DESC
                        ) AS search_rank
                    FROM authorized_chunks
                    WHERE "SearchVector" @@
                        plainto_tsquery('english', {query})
                    ORDER BY ts_rank_cd(
                        "SearchVector",
                        plainto_tsquery('english', {query})
                    ) DESC
                    LIMIT 30
                ),

                combined_results AS (
                    SELECT
                        "Id",
                        SUM(
                            1.0 / (60 + search_rank)
                        )::double precision AS rrf_score
                    FROM (
                        SELECT "Id", search_rank
                        FROM vector_results

                        UNION ALL

                        SELECT "Id", search_rank
                        FROM keyword_results
                    ) results
                    GROUP BY "Id"
                )

                SELECT
                    c."Id" AS "Id",
                    c."DocumentId" AS "DocumentId",
                    c."DocumentTitle" AS "DocumentTitle",
                    c."PageNumber" AS "PageNumber",
                    c."Content" AS "Content",
                    r.rrf_score AS "RrfScore"
                FROM combined_results r
                INNER JOIN authorized_chunks c
                    ON c."Id" = r."Id"
                ORDER BY r.rrf_score DESC
                LIMIT {limit}
                """)
            .ToListAsync(ct);

        return candidates;
    }
} 
