using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using Microsoft.AspNetCore.SignalR;

namespace Infrastructure.Notifications.TiempoReal;

/// <summary>Canal App: empuja la notificación a las conexiones abiertas del usuario (si no hay, no pasa nada).</summary>
public class EnviadorNotificacionTiempoReal : IEnviadorNotificacion
{
    private readonly IHubContext<NotificacionesHub> _hub;

    public EnviadorNotificacionTiempoReal(IHubContext<NotificacionesHub> hub)
    {
        _hub = hub;
    }

    public string Canal => CanalesNotificacion.App;

    public Task EnviarAsync(
        Notificacion notificacion,
        DestinatarioNotificacion destinatario,
        CancellationToken cancellationToken = default) =>
        _hub.Clients.User(notificacion.UsuarioId.ToString()).SendAsync(
            NotificacionesHub.EventoNotificacion,
            new NotificacionDto(
                notificacion.Id, notificacion.Tipo, notificacion.Titulo, notificacion.Texto,
                notificacion.Enlace, notificacion.CreadaEn, notificacion.LeidaEn),
            cancellationToken);
}
