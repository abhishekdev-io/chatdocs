using ChatDocs.Api.Common.Validation;
using ChatDocs.Api.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ChatDocs.Api.Features.Auth.Login;
 
public record LoginCommand(string Email, string Password);
public record LoginResponse(Guid Id, string AccessToken, string Email, string Username, IList<string> Roles);

public static class Login
{
    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/login", Handle)
            .AllowAnonymous()
            .WithTags("Authentication")
            .AddEndpointFilter<ValidationFilter<LoginCommand>>();
    }

    private static async Task<IResult> Handle(
        LoginCommand request,
        SignInManager<AppUser> signInManager,
        UserManager<AppUser> userManager,
        IJwtTokenService tokenService)
    {
        var user = await userManager.FindByEmailAsync(request.Email);

        if (user is null || !user.IsActive)
            return Results.Unauthorized();

        var result = await signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (!result.Succeeded)
            return Results.Unauthorized();

        var roles = await userManager.GetRolesAsync(user);

        var token = await tokenService.GenerateToken(
            user.Id,
            user.Email!,
            roles);

        return Results.Ok(new LoginResponse(
            user.Id,
            token,
            user.Email!,
            user.UserName!,
            roles
        ));
    }
}
