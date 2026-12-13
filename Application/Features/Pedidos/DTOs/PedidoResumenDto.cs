namespace Application.Features.Pedidos.DTOs;

/// <summary>Fila del historial de compras o ventas. Contraparte es el vendedor (en compras) o el comprador (en ventas).</summary>
public record PedidoResumenDto(
    Guid Id,
    Guid PublicacionId,
    string Titulo,
    string? FotoUrl,
    decimal Total,
    string Estado,
    string MetodoPago,
    DateTimeOffset CreadoEn,
    ContrapartePedidoDto Contraparte);

public record ContrapartePedidoDto(Guid Id, string NombreUsuario, string? FotoUrl);
