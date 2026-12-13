namespace Application.Features.Pedidos.DTOs;

/// <summary>Estado del pedido después de una transición.</summary>
public record EstadoPedidoResponse(
    Guid Id,
    string Estado,
    string? NumeroGuia,
    string? GuiaEnvioUrl,
    DateTimeOffset ActualizadoEn);
