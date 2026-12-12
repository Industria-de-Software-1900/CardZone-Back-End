namespace Application.Features.Pagos.DTOs;

/// <summary>Comprobante que el vendedor no confirmó ni rechazó dentro del plazo y aún no se alertó.</summary>
public record PagoSinRespuesta(Guid TransaccionId, Guid PedidoId, DateTimeOffset SubidoEn);
