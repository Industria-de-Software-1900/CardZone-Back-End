using System;

namespace Application.Common.Interfaces;

public record TokenGeneradoDto(string Token, DateTimeOffset ExpiraEn);

public record RefreshTokenGeneradoDto(string TokenPlano, string TokenHash, TimeSpan Vigencia);

public interface IJwtGenerator
{
    TokenGeneradoDto GenerarAccessToken(Guid usuarioId, string nombreUsuario, IReadOnlyList<string> roles);
    RefreshTokenGeneradoDto GenerarRefreshToken();
    string CalcularHashRefreshToken(string refreshTokenPlano);
}