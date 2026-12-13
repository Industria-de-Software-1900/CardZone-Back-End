using Application.Features.Reportes.DTOs;

namespace Application.Features.Reportes.Interfaces;

public interface ICrearReporte
{
    Task<ReporteCreadoDto> EjecutarAsync(CrearReporteRequest request, CancellationToken cancellationToken = default);
}
