using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;

namespace Application.Features.Pedidos.Services;

/// <summary>HU-05.2: el comprador confirma que recibió el pedido; queda Completado y la publicación Vendida.</summary>
public class ConfirmarRecibidoPedido : IConfirmarRecibidoPedido
{
    private readonly IObtenedorPedido _obtenedor;
    private readonly ICompletadorPedido _completador;

    public ConfirmarRecibidoPedido(IObtenedorPedido obtenedor, ICompletadorPedido completador)
    {
        _obtenedor = obtenedor;
        _completador = completador;
    }

    public async Task<EstadoPedidoResponse> EjecutarAsync(Guid pedidoId, CancellationToken cancellationToken = default)
    {
        var (pedido, compradorId) = await _obtenedor.ObtenerComoCompradorAsync(pedidoId, cancellationToken);
        await _completador.CompletarAsync(pedido, compradorId, cancellationToken);
        return MapeoEstadoPedido.ARespuesta(pedido);
    }
}
