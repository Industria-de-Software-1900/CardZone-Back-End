namespace Application.Features.Resenas.DTOs;

public record CrearResenaResponse(
    Guid Id,
    Guid PedidoId,
    Guid CalificadoId,
    string RolCalificado,
    short Estrellas,
    string? Comentario,
    DateTimeOffset CreadoEn);
