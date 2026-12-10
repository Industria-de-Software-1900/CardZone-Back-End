using Application.Common.DTOs;
using Application.Features.Busqueda.DTOs;

namespace Application.Features.Busqueda.Interfaces;

public interface IBuscarPublicaciones
{
    Task<PaginadoResponse<ResultadoBusquedaDto>> EjecutarAsync(
        BuscarPublicacionesQuery query,
        CancellationToken cancellationToken = default);
}
