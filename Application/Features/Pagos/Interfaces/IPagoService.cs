using Application.Common.DTOs;
using Core.Entities;

namespace Application.Features.Pagos.Interfaces;

/// <summary>
/// Mecanismo de pago de un pedido. Hoy: transferencia con comprobante que el vendedor revisa.
/// Una pasarela de pago sería otra implementación sin cambiar los casos de uso ni el controller.
/// Los casos de uso ya validaron la solicitud y quién la hace; cada método persiste sus cambios.
/// </summary>
public interface IPagoService
{
    Task RegistrarComprobanteAsync(Pedido pedido, ArchivoSubido archivo, CancellationToken cancellationToken = default);

    /// <summary>Confirma el pago pendiente y pasa el pedido a Pagado.</summary>
    Task ConfirmarAsync(Pedido pedido, Guid vendedorId, CancellationToken cancellationToken = default);

    /// <summary>Rechaza el pago pendiente; el pedido no avanza.</summary>
    Task RechazarAsync(Pedido pedido, Guid vendedorId, string? motivo, CancellationToken cancellationToken = default);
}
