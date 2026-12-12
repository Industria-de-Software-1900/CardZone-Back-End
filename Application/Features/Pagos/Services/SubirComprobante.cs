using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Interfaces;
using FluentValidation;

namespace Application.Features.Pagos.Services;

/// <summary>HU-10.1: el comprador sube el comprobante (imagen o PDF, máx. 5 MB) de un pedido Pendiente.</summary>
public class SubirComprobante : ISubirComprobante
{
    private readonly IValidator<SubirComprobanteRequest> _validator;
    private readonly IObtenedorPedidoParaPago _obtenedorPedido;
    private readonly IPagoService _pagoService;
    private readonly IObtenerPago _obtenerPago;

    public SubirComprobante(
        IValidator<SubirComprobanteRequest> validator,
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
        SubirComprobanteRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var pedido = await _obtenedorPedido.ObtenerComoCompradorAsync(request.PedidoId, cancellationToken);

        await _pagoService.RegistrarComprobanteAsync(pedido, request.Archivo!, cancellationToken);

        return await _obtenerPago.EjecutarAsync(request.PedidoId, cancellationToken);
    }
}
