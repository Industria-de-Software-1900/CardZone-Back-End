using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Events;

namespace Application.Features.Notificaciones.Manejadores;

/// <summary>
/// HU-07.1: avisa al destinatario de cada mensaje recibido (tipo MensajeNuevo, configurable por canal
/// en sus preferencias). El texto se recorta para la vista previa.
/// </summary>
public class NotificarMensajeNuevo : IManejadorEvento<MensajeEnviado>
{
    private const int LongitudVistaPrevia = 120;

    private readonly INotificacionService _notificaciones;

    public NotificarMensajeNuevo(INotificacionService notificaciones)
    {
        _notificaciones = notificaciones;
    }

    public Task ManejarAsync(MensajeEnviado evento, CancellationToken cancellationToken = default)
    {
        var texto = evento.Texto is null
            ? "Te enviaron una foto."
            : evento.Texto.Length > LongitudVistaPrevia
                ? evento.Texto[..(LongitudVistaPrevia - 1)] + "…"
                : evento.Texto;

        return _notificaciones.NotificarAsync(new SolicitudNotificacion(
            evento.DestinatarioId,
            TiposNotificacion.MensajeNuevo,
            "Nuevo mensaje",
            texto,
            EnlacesNotificacion.Conversacion(evento.ConversacionId)), cancellationToken);
    }
}
