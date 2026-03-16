using Dominio.Entidades;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Infrastructura.Security;

public class JwtService
{
    private readonly IConfiguration _config;

    public JwtService(IConfiguration config)
    {
        _config = config;
    }


    public (string Token, DateTime Expires) CreateAccessToken(Account account)
    {
        var jwt = _config.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["SecretKey"]!));
        var credentials = new SigningCredentials( key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            // Identidad principal
            new(JwtRegisteredClaimNames.Sub, account.Uuid.ToString()),
            new("AccountUuid", account.Uuid.ToString()),
            new("EmployeeUuid", account.EmployeeUuid.ToString()),
            new("NationalId",  account.PersonUu!.NationalId),
            new("CompanyUuid", account.CompanyUuid.ToString()),
            new(ClaimTypes.Email, account.PersonUu!.Email),
            new("role", account.RoleUu!.Name),
            new("RoleLevel", account.RoleUu.Level.ToString()),
            new("RefreshToken", account.AccountTokens.RefreshToken!),
            new("TokenVersion", account.AccountTokens.TokenVersion.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString())
        };

        var durationSeconds = ResolveAccessTokenDurationSeconds(jwt);
        var expires = DateTime.UtcNow.AddSeconds(durationSeconds);
        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: credentials
        );

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
        return (tokenString, expires);
    }

    public string GenerateRefreshToken()
    {
        return Guid.NewGuid().ToString("N");
    }

    private static int ResolveAccessTokenDurationSeconds(IConfigurationSection jwt)
    {
        if (int.TryParse(jwt["AccessTokenDurationInSeconds"], out var seconds) && seconds > 0)
            return seconds;

        if (int.TryParse(jwt["AccessTokenMinutes"], out var legacyMinutes) && legacyMinutes > 0)
            return legacyMinutes * 60;

        return 15 * 60;
    }
}
