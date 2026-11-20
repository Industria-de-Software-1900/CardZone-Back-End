using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Application.Common.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Identity;

public class GeneradorJwt : IJwtGenerator
{
    private readonly JwtOptions _options;

    public GeneradorJwt(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public TokenGeneradoDto GenerarAccessToken(
        Guid usuarioId,
        string nombreUsuario,
        IReadOnlyList<string> roles)
    {
        if (string.IsNullOrWhiteSpace(_options.SecretKey) || Encoding.UTF8.GetByteCount(_options.SecretKey) < 32)
        {
            throw new InvalidOperationException("La variable de entorno Jwt__SecretKey debe tener al menos 32 caracteres.");
        }

        var ahora = DateTimeOffset.UtcNow;
        var expiraEn = ahora.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
            new(ClaimTypes.NameIdentifier, usuarioId.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, nombreUsuario),
            new(ClaimTypes.Name, nombreUsuario),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var rol in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, rol));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: ahora.UtcDateTime,
            expires: expiraEn.UtcDateTime,
            signingCredentials: credentials);

        var tokenSerializado = new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);

        return new TokenGeneradoDto(tokenSerializado, expiraEn);
    }

    public RefreshTokenGeneradoDto GenerarRefreshToken()
    {
        var bytesAleatorios = RandomNumberGenerator.GetBytes(64);
        var tokenPlano = Convert.ToBase64String(bytesAleatorios);
        var tokenHash = CalcularHashRefreshToken(tokenPlano);

        return new RefreshTokenGeneradoDto(
            TokenPlano: tokenPlano,
            TokenHash: tokenHash,
            Vigencia: TimeSpan.FromDays(_options.RefreshTokenDays)
        );
    }

    public string CalcularHashRefreshToken(string refreshTokenPlano)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(refreshTokenPlano));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
