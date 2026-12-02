using System;
using Application.Features.Usuarios.DTOs;
using Application.Features.Usuarios.Interfaces;
using Core.Exceptions;

namespace Application.Features.Usuarios.Services;

public class ObtenerPerfilPublico : IObtenerPerfilPublico
{
    private readonly IPerfilUsuarioReadRepository _readRepository;

    public ObtenerPerfilPublico(IPerfilUsuarioReadRepository readRepository)
    {
        _readRepository = readRepository;
    }

    public async Task<PerfilPublicoResponse> EjecutarAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        var perfil = await _readRepository.ObtenerPerfilPublicoAsync(usuarioId, cancellationToken);

        return perfil ?? throw new NotFoundException($"No se encontró el usuario con identificador '{usuarioId}'.");
    }
}
