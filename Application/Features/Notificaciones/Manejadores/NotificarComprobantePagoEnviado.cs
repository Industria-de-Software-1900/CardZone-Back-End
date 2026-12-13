using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Events;
using Core.Rules;

namespace Application.Features.Notificaciones.Manejadores;

/// <summary>Avisa al vendedor que tiene un comprobante por revisar (obligatorio: pagos).</summary>
public class NotificarComprobantePagoEnviado : IManejadorEvento<ComprobantePagoEnviado>
{
    private readonly INotificacionService _notificaciones;

    public NotificarComprobantePagoEnviado(INotificacionService notificaciones)
    {
        _notificaciones = notificaciones;
    }

    public Task ManejarAsync(ComprobantePagoEnviado evento, CancellationToken cancellationToken = default) =>
        _notificaciones.NotificarAsync(new SolicitudNotificacion(
            evento.VendedorId,
            TiposNotificacion.ComprobanteEnviado,
            "Nuevo comprobante de pago",
            $"El comprador subió el comprobante de pago. Tienes {PlazoConfirmacionPago.Plazo.TotalHours:0} horas para confirmarlo o rechazarlo.",
            EnlacesNotificacion.Pedido(evento.PedidoId)), cancellationToken);
}
