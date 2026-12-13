using Application.Features.Verificaciones.DTOs;

namespace Application.Features.Verificaciones.Interfaces;

public interface IRegistrarReporteVerificacion
{
    Task EjecutarAsync(Guid solicitudId, RegistrarReporteRequest request, CancellationToken cancellationToken = default);
}
