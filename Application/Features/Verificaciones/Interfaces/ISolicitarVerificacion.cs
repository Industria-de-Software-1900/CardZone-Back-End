using Application.Features.Verificaciones.DTOs;

namespace Application.Features.Verificaciones.Interfaces;

public interface ISolicitarVerificacion
{
    Task<EstadoVerificacionDto> EjecutarAsync(Guid publicacionId, CancellationToken cancellationToken = default);
}
