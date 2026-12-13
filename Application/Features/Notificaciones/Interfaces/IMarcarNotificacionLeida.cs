using Application.Common.DTOs;
using Application.Features.Notificaciones.DTOs;

namespace Application.Features.Notificaciones.Interfaces;

public interface IMarcarNotificacionLeida
{
    Task EjecutarAsync(Guid notificacionId, CancellationToken cancellationToken = default);
}
