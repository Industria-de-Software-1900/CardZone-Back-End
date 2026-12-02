using System;
using Application.Features.Usuarios.DTOs;

namespace Application.Features.Usuarios.Interfaces;

public interface IPerfilUsuarioReadRepository
{
    Task<PerfilPublicoResponse?> ObtenerPerfilPublicoAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default);
}
