using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ChatDocs.Api.Features.Auth;
using Microsoft.IdentityModel.Tokens;

namespace ChatDocs.Api.Infrastructure.Authentication
{
    public class JwtTokenService(JwtOptions options) : IJwtTokenService
    {
        private readonly JwtOptions _options = options;
        
        public async Task<string> GenerateToken(Guid userId, string email, IList<string> roles)
        {

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new(JwtRegisteredClaimNames.Email, email),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim("role", role));
            }

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_options.Key));

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _options.Issuer,
                audience: _options.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_options.ExpiryMinutes),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
            
        }
    }
}
