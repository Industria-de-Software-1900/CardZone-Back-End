using Application.Common.DTOs;
using Application.Features.Busqueda.DTOs;

namespace Application.Features.Busqueda.Interfaces;

public interface IBusquedaPublicacionesReadRepository
{
    Task<PaginadoResponse<ResultadoBusquedaDto>> BuscarAsync(
        BuscarPublicacionesQuery query,
        CancellationToken cancellationToken = default);
}
