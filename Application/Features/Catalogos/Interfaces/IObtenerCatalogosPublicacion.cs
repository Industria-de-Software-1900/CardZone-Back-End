using Application.Features.Catalogos.DTOs;

namespace Application.Features.Catalogos.Interfaces;

public interface IObtenerCatalogosPublicacion
{
    Task<CatalogosPublicacionResponse> EjecutarAsync(CancellationToken cancellationToken = default);
}
