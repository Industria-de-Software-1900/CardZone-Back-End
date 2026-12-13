namespace Application.Features.Administracion.DTOs;

public record TransaccionAdminDto(
    Guid Id,
    Guid UsuarioId,
    string Usuario,
    Guid? PedidoId,
    string Concepto,
    decimal Monto,
    string Metodo,
    string Estado,
    string? ComprobanteUrl,
    DateTimeOffset CreadaEn,
    DateTimeOffset? ConfirmadaEn,
    Guid? ConfirmadaPor);
