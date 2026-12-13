using Application.Common.DTOs;
using Application.Features.Notificaciones.DTOs;

namespace Application.Features.Notificaciones.Interfaces;

public interface IActualizarPreferenciasNotificacion
{
    Task<IReadOnlyList<PreferenciaNotificacionDto>> EjecutarAsync(ActualizarPreferenciasRequest request, CancellationToken cancellationToken = default);
}
