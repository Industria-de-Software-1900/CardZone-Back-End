using System;
using Application.Features.Usuarios.DTOs;

namespace Application.Features.Usuarios.Interfaces;

public interface IObtenerPerfilPublico
{
    Task<PerfilPublicoResponse> EjecutarAsync(Guid usuarioId, CancellationToken cancellationToken = default);
}

