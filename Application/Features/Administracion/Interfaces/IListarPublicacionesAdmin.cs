using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

public interface IListarPublicacionesAdmin
{
    Task<PaginadoResponse<PublicacionAdminDto>> EjecutarAsync(FiltroPublicacionesAdmin filtro, CancellationToken cancellationToken = default);
}
