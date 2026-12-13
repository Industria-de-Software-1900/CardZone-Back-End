namespace Application.Features.Pedidos.DTOs;

public record PedidoCreadoResponse(
    Guid Id,
    Guid PublicacionId,
    string Estado,
    string MetodoPago,
    string TipoEntrega,
    string? PuntoEncuentro,
    decimal Precio,
    decimal CostoEntrega,
    decimal Total,
    DateTimeOffset CreadoEn);
