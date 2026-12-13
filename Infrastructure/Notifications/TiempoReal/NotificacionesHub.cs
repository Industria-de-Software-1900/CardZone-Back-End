using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Infrastructure.Notifications.TiempoReal;

/// <summary>
/// HU-14.1: aviso en vivo. El cliente se conecta a /hubs/notificaciones con el access token
/// (?access_token=...) y escucha <see cref="EventoNotificacion"/>. Solo recibe; no expone métodos.
/// SignalR identifica al usuario por el claim NameIdentifier del JWT.
/// </summary>
[Authorize]
public class NotificacionesHub : Hub
{
    public const string Ruta = "/hubs/notificaciones";
    public const string EventoNotificacion = "NotificacionRecibida";
}
