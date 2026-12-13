using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Events;

namespace Application.Features.Notificaciones.Manejadores;

/// <summary>Avisa al comprador que su pago se confirmó (obligatorio: pagos).</summary>
public class NotificarPagoConfirmado : IManejadorEvento<PagoConfirmado>
{
    private readonly INotificacionService _notificaciones;

    public NotificarPagoConfirmado(INotificacionService notificaciones)
    {
        _notificaciones = notificaciones;
    }

    public Task ManejarAsync(PagoConfirmado evento, CancellationToken cancellationToken = default) =>
        _notificaciones.NotificarAsync(new SolicitudNotificacion(
            evento.CompradorId,
            TiposNotificacion.PagoConfirmado,
            "Pago confirmado",
            "El vendedor confirmó tu pago. Tu pedido ya está pagado.",
            EnlacesNotificacion.Pedido(evento.PedidoId)), cancellationToken);
}
