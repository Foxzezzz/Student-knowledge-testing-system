using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using KnowledgeTesting.Api.Data;
using Microsoft.IdentityModel.Tokens;

namespace KnowledgeTesting.Api.Services;

public class JwtSettings
{
    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "KnowledgeTesting";
    public string Audience { get; set; } = "KnowledgeTesting.Desktop";
    public int LifetimeMinutes { get; set; } = 480;
}

public class TokenService
{
    private readonly JwtSettings settings;

    public TokenService(JwtSettings settings)
    {
        this.settings = settings;
    }

    public (string Token, DateTime ExpiresAt) Create(UserEntity user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Login),
            new Claim(ClaimTypes.Role, user.Role)
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key));
        var expires = DateTime.UtcNow.AddMinutes(settings.LifetimeMinutes);
        var token = new JwtSecurityToken(
            settings.Issuer,
            settings.Audience,
            claims,
            expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
