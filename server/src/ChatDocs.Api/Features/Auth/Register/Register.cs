using ChatDocs.Api.Common.Validation;
using ChatDocs.Api.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ChatDocs.Api.Features.Auth.Register;

public record RegisterCommand(string Username, string Email, string Password);
 
public record RegisterResponse(Guid UserId, string Username, string Email);

public static class Register
{
    private const string DefaultRole = "Employee";

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/register", Handle)
            .AllowAnonymous()
            .WithTags("Authentication")
            .AddEndpointFilter<ValidationFilter<RegisterCommand>>();
    }

    private static async Task<IResult> Handle(
        RegisterCommand request,
        UserManager<AppUser> userManager)
    {
        var user = new AppUser
        {
            UserName = request.Username,
            Email = request.Email,
            IsActive = true
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return ToProblem(result);

        var roleResult = await userManager.AddToRoleAsync(user, DefaultRole);
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return ToProblem(roleResult);
        }

        return Results.Json(
            new RegisterResponse(user.Id, user.UserName!, user.Email!),
            statusCode: StatusCodes.Status201Created);
    }

    private static IResult ToProblem(IdentityResult result) =>
        Results.ValidationProblem(
            result.Errors.ToDictionary(e => e.Code, e => new[] { e.Description }));
}
