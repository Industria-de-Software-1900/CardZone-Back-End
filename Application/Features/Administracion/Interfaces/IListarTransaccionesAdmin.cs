using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

public interface IListarTransaccionesAdmin
{
    Task<PaginadoResponse<TransaccionAdminDto>> EjecutarAsync(FiltroTransaccionesAdmin filtro, CancellationToken cancellationToken = default);
}
