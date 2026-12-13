using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Events;

namespace Application.Features.Notificaciones.Manejadores;

/// <summary>Avisa al comprador que su comprobante fue rechazado y por qué (obligatorio: pagos).</summary>
public class NotificarPagoRechazado : IManejadorEvento<PagoRechazado>
{
    private readonly INotificacionService _notificaciones;

    public NotificarPagoRechazado(INotificacionService notificaciones)
    {
        _notificaciones = notificaciones;
    }

    public Task ManejarAsync(PagoRechazado evento, CancellationToken cancellationToken = default)
    {
        var motivo = string.IsNullOrWhiteSpace(evento.Motivo) ? string.Empty : $" Motivo: {evento.Motivo.Trim()}.";

        return _notificaciones.NotificarAsync(new SolicitudNotificacion(
            evento.CompradorId,
            TiposNotificacion.PagoRechazado,
            "Comprobante rechazado",
            $"El vendedor rechazó tu comprobante de pago.{motivo} Puedes subir uno nuevo.",
            EnlacesNotificacion.Pedido(evento.PedidoId)), cancellationToken);
    }
}
