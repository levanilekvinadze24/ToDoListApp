using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TodoListApp.WebApi.Identity;

namespace TodoListApp.WebApi.Services
{
    public sealed class TokenService : ITokenService
    {
        private readonly IConfiguration cfg;

        public TokenService(IConfiguration cfg)
        {
            this.cfg = cfg;
        }

        public string CreateToken(ApplicationUser user, IList<string> roles)
        {
            var jwt = this.cfg.GetSection("Jwt");
            var key = jwt["Key"] ?? throw new InvalidOperationException("Jwt:Key missing");
            var issuer = jwt["Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer missing");
            var audience = jwt["Audience"] ?? throw new InvalidOperationException("Jwt:Audience missing");

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new (ClaimTypes.NameIdentifier, user.Id),
                new (ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
                new (ClaimTypes.Email, user.Email ?? string.Empty),
            };

            foreach (var r in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, r));
            }

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.AddHours(8),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
