using System;
using Application.Features.Cuentas.DTOs;

namespace Application.Features.Cuentas.Interfaces;

public interface ICerrarSesion
{
    Task EjecutarAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);
}
