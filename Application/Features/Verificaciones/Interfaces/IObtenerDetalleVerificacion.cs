using Application.Features.Verificaciones.DTOs;

namespace Application.Features.Verificaciones.Interfaces;

public interface IObtenerDetalleVerificacion
{
    Task<DetalleVerificacionDto> EjecutarAsync(Guid solicitudId, CancellationToken cancellationToken = default);
}
