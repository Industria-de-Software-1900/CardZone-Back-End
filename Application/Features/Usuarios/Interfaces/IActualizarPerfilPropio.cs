using System;
using Application.Features.Usuarios.DTOs;

namespace Application.Features.Usuarios.Interfaces;

public interface IActualizarPerfilPropio
{
    Task<PerfilPublicoResponse> EjecutarAsync(ActualizarPerfilRequest request, CancellationToken cancellationToken = default);
}
