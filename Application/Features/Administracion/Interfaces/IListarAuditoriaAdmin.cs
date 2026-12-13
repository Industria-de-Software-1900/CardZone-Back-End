using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

public interface IListarAuditoriaAdmin
{
    Task<PaginadoResponse<AccionAdminDto>> EjecutarAsync(FiltroAuditoriaAdmin filtro, CancellationToken cancellationToken = default);
}
