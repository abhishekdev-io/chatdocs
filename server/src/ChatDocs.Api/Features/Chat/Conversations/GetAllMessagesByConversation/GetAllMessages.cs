using System.Text.Json;
using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Common.Pagination;
using ChatDocs.Api.Features.Chat.Services;
using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Chat.Conversations.GetAllMessagesByConversation;

public static class GetAllMessages
{
    public static void MapEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapGet("/chat/conversations/{conversationId:guid}/messages", Handle)
            .RequireAuthorization()
            .WithName("GetChatMessages")
            .WithTags("Chat");
    }
 
    private static async Task<Results<Ok<PagedResult<ChatMessageResponse>>,BadRequest,NotFound>> Handle(
        [FromRoute]Guid conversationId,
        [FromServices]AppDbContext context,
        [FromServices]ICurrentUser currentUser,
        CancellationToken cancellationToken,
        [FromQuery]int pageNumber = 1,
        [FromQuery]int pageSize = 50)
    {
        if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
           return TypedResults.BadRequest();

        var userId = currentUser.UserId;

        var conversationExists = await context.Conversations
            .AnyAsync(
                c => c.Id == conversationId
                     && c.UserId == userId,
                cancellationToken);

        if (!conversationExists)
            return TypedResults.NotFound();

        var query = context.ChatMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId);
        
        var totalCount = await query.CountAsync(cancellationToken);
        
        var messages = await query
            .OrderBy(m => m.CreatedAt)
            .ThenBy(m => m.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new ChatMessageResponse(
                Id: m.Id,
                Role: m.Role,
                Content: m.Content,
                Sources: m.Sources == null
                    ? null
                    : JsonSerializer.Deserialize<List<SourceReference>>(m.Sources),
                CreatedAt: m.CreatedAt))
            .ToListAsync(cancellationToken);

        var response = new PagedResult<ChatMessageResponse>
        {
            Items = messages,
            Page = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount,
        };
            
        return TypedResults.Ok(response);
    }
}
