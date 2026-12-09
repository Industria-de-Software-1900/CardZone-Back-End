using Application.Common.DTOs;
using Application.Features.Publicaciones.DTOs;

namespace Application.Features.Publicaciones.Interfaces;

public interface IMisPublicacionesReadRepository
{
    Task<PaginadoResponse<MiPublicacionResumenDto>> ListarAsync(
        Guid vendedorId,
        MisPublicacionesQuery query,
        CancellationToken cancellationToken = default);
}
