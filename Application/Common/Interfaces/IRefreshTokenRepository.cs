using System;
using Core.Entities;

namespace Application.Common.Interfaces;

public interface IRefreshTokenRepository
{
    Task AgregarAsync(TokenRefresh token, CancellationToken cancellationToken = default);
    Task<TokenRefresh?> ObtenerPorHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task RevocarTodosPorUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default);
}
