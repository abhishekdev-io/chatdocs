using ChatDocs.Api.Common.AuthContext;
using ChatDocs.Api.Common.Pagination;
using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Chat.Conversations.GetAllConversation;
 
public static class GetAllConversation
{
    public static void MapEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapGet("/chat/conversations", Handle)
            .RequireAuthorization()
            .WithName("GetConversations")
            .WithTags("Chat");
    }

    private static async Task<Results<Ok<PagedResult<ConversationResponse>>,BadRequest>> Handle(
        [FromServices]AppDbContext context,
        [FromServices]ICurrentUser currentUser,
        CancellationToken cancellationToken,
        [FromQuery]int pageNumber = 1,
        [FromQuery]int pageSize = 20
        )
    {
        if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
           return TypedResults.BadRequest();

        var userId = currentUser.UserId;

        var query = context.Conversations
            .AsNoTracking()
            .Where(c => c.UserId == userId);

        var totalCount = await query.CountAsync(cancellationToken);

        var conversations = await query
            .OrderByDescending(c => c.UpdatedAt)
            .ThenByDescending(c => c.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new ConversationResponse(
                c.Id,
                c.Title,
                c.CreatedAt,
                c.UpdatedAt
            ))
            .ToListAsync(cancellationToken);

        var response = new PagedResult<ConversationResponse>
        {
            Items = conversations,
            Page = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount,
        };
            
        return TypedResults.Ok(response);
    }
}
