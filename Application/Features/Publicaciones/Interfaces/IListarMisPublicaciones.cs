using Application.Common.DTOs;
using Application.Features.Publicaciones.DTOs;

namespace Application.Features.Publicaciones.Interfaces;

public interface IListarMisPublicaciones
{
    Task<PaginadoResponse<MiPublicacionResumenDto>> EjecutarAsync(
        MisPublicacionesQuery query, CancellationToken cancellationToken = default);
}
