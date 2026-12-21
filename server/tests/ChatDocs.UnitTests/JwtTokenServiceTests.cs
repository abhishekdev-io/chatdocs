using System.IdentityModel.Tokens.Jwt;
using ChatDocs.Api.Infrastructure.Authentication;

namespace ChatDocs.UnitTests;

public class JwtTokenServiceTests
{
    [Fact]
    public async Task GenerateToken_IncludesExpectedClaimsIssuerAudienceAndExpiry()
    {
        var options = new JwtOptions
        {
            Issuer = "ChatDocs.Api.Test",
            Audience = "ChatDocs.Client.Test",
            Key = "this-is-a-super-secret-test-key-with-at-least-32-bytes!",
            ExpiryMinutes = 45
        };

        var service = new JwtTokenService(options);
        var userId = Guid.NewGuid();
        var email = "jane@chatdocs.test";
        var roles = new List<string> { "Admin", "Employee" };

        var before = DateTime.UtcNow;
        var tokenString = await service.GenerateToken(userId, email, roles);
        var after = DateTime.UtcNow;

        Assert.False(string.IsNullOrWhiteSpace(tokenString));

        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(tokenString);

        Assert.Equal(options.Issuer, token.Issuer);
        Assert.Contains(options.Audience, token.Audiences);
        Assert.Equal(userId.ToString(), token.Subject);
        Assert.Equal(email, token.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.NotNull(token.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti));

        var roleClaims = token.Claims.Where(c => c.Type == "role").Select(c => c.Value).ToList();
        Assert.Equal(roles, roleClaims);

        Assert.InRange(
            token.ValidTo,
            before.AddMinutes(44),
            after.AddMinutes(46));
    }
}
