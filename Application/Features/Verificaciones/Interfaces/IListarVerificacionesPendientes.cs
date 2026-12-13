using Application.Common.DTOs;
using Application.Features.Verificaciones.DTOs;

namespace Application.Features.Verificaciones.Interfaces;

public interface IListarVerificacionesPendientes
{
    Task<PaginadoResponse<VerificacionPendienteDto>> EjecutarAsync(
        ListarVerificacionesPendientesQuery query,
        CancellationToken cancellationToken = default);
}
