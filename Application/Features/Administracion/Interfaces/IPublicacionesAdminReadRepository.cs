using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

public interface IPublicacionesAdminReadRepository
{
    /// <summary>Publicaciones con su vendedor, más recientes primero.</summary>
    Task<PaginadoResponse<PublicacionAdminDto>> ListarAsync(FiltroPublicacionesAdmin filtro, CancellationToken cancellationToken = default);
}
