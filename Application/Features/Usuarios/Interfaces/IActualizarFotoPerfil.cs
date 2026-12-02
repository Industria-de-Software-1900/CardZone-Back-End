using System;
using Application.Features.Usuarios.DTOs;

namespace Application.Features.Usuarios.Interfaces;

public interface IActualizarFotoPerfil
{
    Task<ActualizarFotoPerfilResponse> EjecutarAsync(
        Stream contenido,
        string nombreArchivo,
        string contentType,
        long tamanoBytes,
        CancellationToken cancellationToken = default);
}
