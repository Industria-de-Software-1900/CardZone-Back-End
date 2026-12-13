using Application.Common.DTOs;
using Application.Features.Notificaciones.DTOs;

namespace Application.Features.Notificaciones.Interfaces;

public interface IMarcarTodasNotificacionesLeidas
{
    Task EjecutarAsync(CancellationToken cancellationToken = default);
}
