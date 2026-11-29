using System;

namespace Application.Features.Usuarios.Interfaces;

public interface IPerfilUsuarioWriteService
{
    Task<(bool Exitoso, string? Error)> ActualizarDatosBasicosAsync(
        Guid usuarioId,
        string nombreUsuario,
        string ciudad,
        string? descripcion,
        CancellationToken cancellationToken = default);

    Task<string?> ObtenerFotoActualAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default);

    Task ActualizarFotoUrlAsync(
        Guid usuarioId,
        string nuevaFotoUrl,
        CancellationToken cancellationToken = default);
}
