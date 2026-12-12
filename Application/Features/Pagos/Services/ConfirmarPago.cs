using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Interfaces;

namespace Application.Features.Pagos.Services;

/// <summary>HU-10.1: el vendedor confirma el comprobante y el pedido pasa a Pagado.</summary>
public class ConfirmarPago : IConfirmarPago
{
    private readonly IObtenedorPedidoParaPago _obtenedorPedido;
    private readonly IPagoService _pagoService;
    private readonly IObtenerPago _obtenerPago;

    public ConfirmarPago(IObtenedorPedidoParaPago obtenedorPedido, IPagoService pagoService, IObtenerPago obtenerPago)
    {
        _obtenedorPedido = obtenedorPedido;
        _pagoService = pagoService;
        _obtenerPago = obtenerPago;
    }

    public async Task<PagoPedidoResponse> EjecutarAsync(Guid pedidoId, CancellationToken cancellationToken = default)
    {
        var pedido = await _obtenedorPedido.ObtenerComoVendedorAsync(pedidoId, cancellationToken);

        await _pagoService.ConfirmarAsync(pedido, pedido.VendedorId, cancellationToken);

        return await _obtenerPago.EjecutarAsync(pedidoId, cancellationToken);
    }
}
