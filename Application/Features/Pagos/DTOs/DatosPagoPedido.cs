namespace Application.Features.Pagos.DTOs;

/// <summary>Lectura del pedido con su último pago (concepto Pedido) y la nota de su último rechazo.</summary>
public record DatosPagoPedido(
    Guid PedidoId,
    Guid CompradorId,
    Guid VendedorId,
    decimal Total,
    string? EstadoTransaccion,
    string? ComprobanteUrl,
    DateTimeOffset? ComprobanteSubidoEn,
    string? NotaUltimoRechazo);
