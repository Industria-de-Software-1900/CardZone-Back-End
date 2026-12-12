namespace Application.Features.Pagos.DTOs;

/// <summary>Estado del pago de un pedido. Lo devuelven todas las rutas de pago.</summary>
/// <param name="Rol">"comprador" o "vendedor": quién hace la consulta.</param>
/// <param name="Estado">Ver <see cref="EstadosPagoPedido"/>.</param>
/// <param name="VenceEn">Fin del plazo de 48 h del vendedor; solo mientras el comprobante está en revisión.</param>
/// <param name="MotivoRechazo">Solo si el último comprobante fue rechazado y el vendedor dio un motivo.</param>
public record PagoPedidoResponse(
    Guid PedidoId,
    string Rol,
    decimal Total,
    string Estado,
    ComprobantePagoDto? Comprobante,
    DateTimeOffset? VenceEn,
    string? MotivoRechazo);

public record ComprobantePagoDto(string Url, string TipoContenido, string Nombre, DateTimeOffset SubidoEn);
