using Application.Features.Pedidos.DTOs;

namespace Application.Features.Pedidos.Interfaces;

public interface ICrearPedido
{
    /// <summary>El usuario actual compra al precio publicado.</summary>
    Task<PedidoCreadoResponse> EjecutarAsync(CrearPedidoRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// HU-07.2: al aceptar una oferta, el autor de la oferta compra al precio acordado. Si ya hay una
    /// transacción abierta (la de aceptar la oferta), se une a ella.
    /// </summary>
    Task<PedidoCreadoResponse> EjecutarDesdeOfertaAsync(
        Guid compradorId, CrearPedidoRequest request, OfertaAceptada oferta, CancellationToken cancellationToken = default);
}
