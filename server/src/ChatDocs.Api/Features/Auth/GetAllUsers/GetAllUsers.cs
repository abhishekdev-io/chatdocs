using ChatDocs.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ChatDocs.Api.Features.Auth.GetAllUsers;
 
public static class GetAllUsers
{
    public static IEndpointRouteBuilder MapEndpoint(
        this IEndpointRouteBuilder app)
    {
        app.MapGet("/users", Handle)
            .WithTags("Users")
            .RequireAuthorization("AdminOnly");

        return app;
    }

    private static async Task<Ok<List<UserResponse>>> Handle(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        var users = await (
            from user in context.Users
            join ur in context.UserRoles
                on user.Id equals ur.UserId into userRoles
            select new
            {
                User = user,
                Roles = userRoles
                    .Join(
                        context.Roles,
                        ur => ur.RoleId,
                        role => role.Id,
                        (ur, role) => role.Name!
                    )
                    .ToList()
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var result = users.Select(user => new UserResponse(
            user.User.Id,
            user.User.UserName!,
            user.User.Email!,
            user.Roles
        )).ToList();

        return TypedResults.Ok(result);
    }
 
}
