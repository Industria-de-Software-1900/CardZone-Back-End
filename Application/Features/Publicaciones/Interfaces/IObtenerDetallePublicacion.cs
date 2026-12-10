using Application.Features.Publicaciones.DTOs;

namespace Application.Features.Publicaciones.Interfaces;

public interface IObtenerDetallePublicacion
{
    Task<DetallePublicacionDto> EjecutarAsync(Guid id, CancellationToken cancellationToken = default);
}
