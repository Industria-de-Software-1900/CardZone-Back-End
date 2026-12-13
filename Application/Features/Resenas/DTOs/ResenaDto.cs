namespace Application.Features.Resenas.DTOs;

public record ResenaDto(
    Guid Id,
    Guid PedidoId,
    short Estrellas,
    string? Comentario,
    string RolCalificado,
    DateTimeOffset CreadoEn,
    AutorResenaDto Autor);

public record AutorResenaDto(Guid Id, string NombreUsuario, string? FotoUrl);
