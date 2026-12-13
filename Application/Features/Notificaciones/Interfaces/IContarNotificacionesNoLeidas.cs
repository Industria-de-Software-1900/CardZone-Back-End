using Application.Common.DTOs;
using Application.Features.Notificaciones.DTOs;

namespace Application.Features.Notificaciones.Interfaces;

public interface IContarNotificacionesNoLeidas
{
    Task<ContadorNoLeidasResponse> EjecutarAsync(CancellationToken cancellationToken = default);
}
