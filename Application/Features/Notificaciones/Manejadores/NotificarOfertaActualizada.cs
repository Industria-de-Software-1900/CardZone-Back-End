using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Events;
using Core.Rules;

namespace Application.Features.Notificaciones.Manejadores;

/// <summary>
/// HU-07.2: avisa a la otra parte. Ofertas y contraofertas usan el tipo OfertaRecibida; aceptar y rechazar,
/// OfertaAceptada ("Respuestas a las ofertas que haces"). El enlace lleva al chat.
/// </summary>
public class NotificarOfertaActualizada : IManejadorEvento<OfertaActualizada>
{
    private readonly INotificacionService _notificaciones;

    public NotificarOfertaActualizada(INotificacionService notificaciones)
    {
        _notificaciones = notificaciones;
    }

    public Task ManejarAsync(OfertaActualizada evento, CancellationToken cancellationToken = default)
    {
        var monto = MontosOferta.Lempiras(evento.Monto);
        var (tipo, titulo, texto) = evento.Accion switch
        {
            OfertaActualizada.Ofrecida => (TiposNotificacion.OfertaRecibida, "Nueva oferta", $"Te ofrecieron {monto}."),
            OfertaActualizada.Contraofertada => (TiposNotificacion.OfertaRecibida, "Nueva contraoferta", $"Te contraofertaron {monto}."),
            OfertaActualizada.Aceptada => (TiposNotificacion.OfertaAceptada, "Oferta aceptada", $"Aceptaron la oferta de {monto}."),
            _ => (TiposNotificacion.OfertaAceptada, "Oferta rechazada", $"Rechazaron la oferta de {monto}.")
        };

        return _notificaciones.NotificarAsync(new SolicitudNotificacion(
            evento.DestinatarioId, tipo, titulo, texto, EnlacesNotificacion.Conversacion(evento.ConversacionId)),
            cancellationToken);
    }
}
