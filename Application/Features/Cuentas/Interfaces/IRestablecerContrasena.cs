using System;
using Application.Features.Cuentas.DTOs;
using Application.Features.Cuentas.Validators;

namespace Application.Features.Cuentas.Interfaces;

public interface IRestablecerContrasena
{
    Task EjecutarAsync(RestablecerContrasenaRequest request, CancellationToken cancellationToken);
}
