using Application.Features.Pagos.DTOs;

namespace Application.Features.Pagos.Interfaces;

public interface IObtenerPago
{
    /// <summary>Estado del pago visto por el comprador o el vendedor del pedido.</summary>
    Task<PagoPedidoResponse> EjecutarAsync(Guid pedidoId, CancellationToken cancellationToken = default);
}
