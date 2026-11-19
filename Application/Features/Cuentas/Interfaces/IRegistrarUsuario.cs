using System;
using Application.Features.Cards.DTOs;

namespace Application.Features.Cuentas.Interfaces;

public interface IRegistrarUsuario
{
    Task<RegistroResponse> EjecutarAsync(RegistroRequest request, CancellationToken cancellationToken = default);
}
