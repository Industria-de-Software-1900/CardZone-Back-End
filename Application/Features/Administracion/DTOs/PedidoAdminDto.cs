namespace Application.Features.Administracion.DTOs;

public record PedidoAdminDto(
    Guid Id,
    Guid PublicacionId,
    string Titulo,
    Guid CompradorId,
    string Comprador,
    Guid VendedorId,
    string Vendedor,
    decimal Total,
    string MetodoPago,
    string Estado,
    DateTimeOffset CreadoEn);
