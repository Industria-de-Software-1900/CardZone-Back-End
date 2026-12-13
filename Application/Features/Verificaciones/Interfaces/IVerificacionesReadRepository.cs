using Application.Common.DTOs;
using Application.Features.Verificaciones.DTOs;

namespace Application.Features.Verificaciones.Interfaces;

public interface IVerificacionesReadRepository
{
    /// <summary>Pendientes y las EnRevision asignadas a este verificador, de la más antigua a la más nueva.</summary>
    Task<PaginadoResponse<VerificacionPendienteDto>> ListarPendientesAsync(
        Guid verificadorId,
        ListarVerificacionesPendientesQuery query,
        CancellationToken cancellationToken = default);

    Task<DetalleVerificacionDto?> ObtenerDetalleAsync(Guid solicitudId, CancellationToken cancellationToken = default);
}
