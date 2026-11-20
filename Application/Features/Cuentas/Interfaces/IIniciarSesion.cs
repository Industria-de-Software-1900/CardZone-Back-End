using System;
using Application.Features.Cuentas.DTOs;

namespace Application.Features.Cuentas.Interfaces;

public interface IIniciarSesion
{
        Task<AuthTokensResponse> EjecutarAsync(LoginRequest request, string? userAgent = null, CancellationToken cancellationToken = default);
}
