using Application.Features.Publicaciones.DTOs;

namespace Application.Features.Publicaciones.Interfaces;

public interface ICupoPublicacionesReadRepository
{
    /// <summary>
    /// Devuelve null si el usuario no existe.
    /// </summary>
    Task<CupoPublicacionesDto?> ObtenerCupoAsync(Guid usuarioId, CancellationToken cancellationToken = default);
}
