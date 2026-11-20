using System;
using Application.Features.Cuentas.DTOs;

namespace Application.Features.Cuentas.Interfaces;

public interface IRefrescarToken
{
    Task<AuthTokensResponse> EjecutarAsync(RefreshTokenRequest request, string? userAgent = null, CancellationToken cancellationToken = default);
}
