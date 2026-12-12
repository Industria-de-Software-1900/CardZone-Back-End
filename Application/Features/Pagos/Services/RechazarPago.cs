using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Interfaces;
using FluentValidation;

namespace Application.Features.Pagos.Services;

/// <summary>HU-10.1: el vendedor rechaza el comprobante; el pedido no avanza (EP-10).</summary>
public class RechazarPago : IRechazarPago
{
    private readonly IValidator<RechazarPagoRequest> _validator;
    private readonly IObtenedorPedidoParaPago _obtenedorPedido;
    private readonly IPagoService _pagoService;
    private readonly IObtenerPago _obtenerPago;

    public RechazarPago(
        IValidator<RechazarPagoRequest> validator,
        IObtenedorPedidoParaPago obtenedorPedido,
        IPagoService pagoService,
        IObtenerPago obtenerPago)
    {
        _validator = validator;
        _obtenedorPedido = obtenedorPedido;
        _pagoService = pagoService;
        _obtenerPago = obtenerPago;
    }

    public async Task<PagoPedidoResponse> EjecutarAsync(
        Guid pedidoId,
        RechazarPagoRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var pedido = await _obtenedorPedido.ObtenerComoVendedorAsync(pedidoId, cancellationToken);

        await _pagoService.RechazarAsync(pedido, pedido.VendedorId, request.Motivo, cancellationToken);

        return await _obtenerPago.EjecutarAsync(pedidoId, cancellationToken);
    }
}
