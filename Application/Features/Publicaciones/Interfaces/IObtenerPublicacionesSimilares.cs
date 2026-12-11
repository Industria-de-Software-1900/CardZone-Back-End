using Application.Features.Publicaciones.DTOs;

namespace Application.Features.Publicaciones.Interfaces;

public interface IObtenerPublicacionesSimilares
{
    Task<IReadOnlyList<PublicacionSimilarDto>> EjecutarAsync(Guid id, CancellationToken cancellationToken = default);
}
