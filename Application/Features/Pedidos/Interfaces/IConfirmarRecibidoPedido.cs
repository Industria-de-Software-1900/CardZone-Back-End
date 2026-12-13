using Application.Features.Pedidos.DTOs;

namespace Application.Features.Pedidos.Interfaces;

/// <summary>HU-05.2: Comprador: confirma que lo recibió; el pedido queda Completado.</summary>
public interface IConfirmarRecibidoPedido
{
    Task<EstadoPedidoResponse> EjecutarAsync(Guid pedidoId, CancellationToken cancellationToken = default);
}
