using Application.Features.Pedidos.DTOs;

namespace Application.Features.Pedidos.Interfaces;

/// <summary>HU-05.2: Comprador o vendedor, antes de enviar; la publicación vuelve a estar a la venta.</summary>
public interface ICancelarPedido
{
    Task<EstadoPedidoResponse> EjecutarAsync(Guid pedidoId, CancelarPedidoRequest request, CancellationToken cancellationToken = default);
}
