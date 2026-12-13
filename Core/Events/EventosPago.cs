namespace Core.Events;

/// <summary>HU-10.1: el comprador subió un comprobante; el vendedor debe revisarlo en 48 h.</summary>
public record ComprobantePagoEnviado(Guid PedidoId, Guid CompradorId, Guid VendedorId, DateTimeOffset OcurridoEn)
    : IEventoDominio;

/// <summary>HU-10.1: el vendedor confirmó el pago y el pedido pasó a Pagado.</summary>
public record PagoConfirmado(Guid PedidoId, Guid CompradorId, Guid VendedorId, DateTimeOffset OcurridoEn)
    : IEventoDominio;

/// <summary>HU-10.1: el vendedor rechazó el comprobante; el pedido no avanza.</summary>
public record PagoRechazado(Guid PedidoId, Guid CompradorId, Guid VendedorId, string? Motivo, DateTimeOffset OcurridoEn)
    : IEventoDominio;
