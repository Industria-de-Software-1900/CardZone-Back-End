using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Pagos.Interfaces;
using Core.Entities;
using Core.Events;
using Core.Exceptions;

namespace Application.Features.Pagos.Services;

/// <summary>
/// IPagoService para transferencia bancaria: el comprador sube el comprobante y el vendedor lo revisa.
/// </summary>
public class PagoPorTransferenciaService : IPagoService
{
    private const string CarpetaComprobantes = "comprobantes";

    private readonly IPagoWriteRepository _writeRepository;
    private readonly IAlmacenamientoArchivos _almacenamiento;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly IPublicadorEventos _eventos;

    public PagoPorTransferenciaService(
        IPagoWriteRepository writeRepository,
        IAlmacenamientoArchivos almacenamiento,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        IPublicadorEventos eventos)
    {
        _writeRepository = writeRepository;
        _almacenamiento = almacenamiento;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _eventos = eventos;
    }

    public async Task RegistrarComprobanteAsync(
        Pedido pedido,
        ArchivoSubido archivo,
        CancellationToken cancellationToken = default)
    {
        pedido.ValidarPagoPorComprobante();

        var ultimoPago = await _writeRepository.ObtenerUltimoPagoAsync(pedido.Id, cancellationToken);
        if (ultimoPago is { ImpideNuevoComprobante: true })
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.EstadoInvalido,
                ultimoPago.EstaEsperandoDecision
                    ? "Ya enviaste un comprobante; espera a que el vendedor lo revise."
                    : "El pago de este pedido ya fue confirmado.");
        }

        // Clave final: comprobantes/{pedidoId}/{guid}{ext}
        var url = await _almacenamiento.SubirArchivoAsync(
            archivo.Contenido,
            archivo.NombreArchivo,
            archivo.ContentType,
            $"{CarpetaComprobantes}/{pedido.Id}",
            cancellationToken);

        var ahora = _timeProvider.GetUtcNow();
        try
        {
            _writeRepository.AgregarTransaccion(Transaccion.CrearPagoConComprobante(pedido, url, ahora));
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Compensación: sin registro en BD, el archivo subido queda huérfano.
            await _almacenamiento.EliminarArchivoAsync(url, CancellationToken.None);
            throw;
        }

        await _eventos.PublicarAsync(
            new ComprobantePagoEnviado(pedido.Id, pedido.CompradorId, pedido.VendedorId, ahora), cancellationToken);
    }

    public async Task ConfirmarAsync(Pedido pedido, Guid vendedorId, CancellationToken cancellationToken = default)
    {
        var pago = await ObtenerPagoPorDecidirAsync(pedido, cancellationToken);
        var ahora = _timeProvider.GetUtcNow();

        pago.Confirmar(vendedorId, ahora);
        _writeRepository.AgregarHistorial(pedido.MarcarPagado(vendedorId, ahora));

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _eventos.PublicarAsync(
            new PagoConfirmado(pedido.Id, pedido.CompradorId, vendedorId, ahora), cancellationToken);
    }

    public async Task RechazarAsync(
        Pedido pedido,
        Guid vendedorId,
        string? motivo,
        CancellationToken cancellationToken = default)
    {
        var pago = await ObtenerPagoPorDecidirAsync(pedido, cancellationToken);
        var ahora = _timeProvider.GetUtcNow();

        pago.Rechazar();
        _writeRepository.AgregarHistorial(pedido.RegistrarPagoRechazado(vendedorId, motivo, ahora));

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _eventos.PublicarAsync(
            new PagoRechazado(pedido.Id, pedido.CompradorId, vendedorId, motivo, ahora), cancellationToken);
    }

    private async Task<Transaccion> ObtenerPagoPorDecidirAsync(Pedido pedido, CancellationToken cancellationToken)
    {
        pedido.ValidarPagoPorComprobante();

        var pago = await _writeRepository.ObtenerUltimoPagoAsync(pedido.Id, cancellationToken);
        if (pago is not { EstaEsperandoDecision: true })
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.EstadoInvalido,
                "No hay un comprobante pendiente de revisión en este pedido.");
        }

        return pago;
    }
}
