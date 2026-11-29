using System;
using Application.Features.Cuentas.DTOs;

namespace Application.Features.Cuentas.Services;

public interface ISolicitarRecuperacionContrasena
{
    Task EjecutarAsync(RecuperarContrasenaRequest request, CancellationToken cancellationToken = default);
}
