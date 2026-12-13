using Application.Common.DTOs;
using Application.Features.Notificaciones.DTOs;

namespace Application.Features.Notificaciones.Interfaces;

public interface IObtenerPreferenciasNotificacion
{
    Task<IReadOnlyList<PreferenciaNotificacionDto>> EjecutarAsync(CancellationToken cancellationToken = default);
}
