using Application.Features.Pagos.DTOs;

namespace Application.Features.Pagos.Interfaces;

public interface IPagoReadRepository
{
    /// <summary>Pedido con su último pago; null si el pedido no existe.</summary>
    Task<DatosPagoPedido?> ObtenerAsync(Guid pedidoId, CancellationToken cancellationToken = default);
}
