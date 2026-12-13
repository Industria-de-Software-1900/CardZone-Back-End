namespace Application.Features.Reportes.DTOs;

/// <summary>
/// Cuerpo de POST /reportes. TipoObjetivo: "Usuario" o "Publicacion". Motivo: "Estafa", "ArticuloFalso",
/// "PerfilFalso" o "Inapropiado". ObjetivoId es el id del usuario o de la publicación reportada.
/// </summary>
public record CrearReporteRequest(string TipoObjetivo, Guid ObjetivoId, string Motivo, string? Comentario);

public record ReporteCreadoDto(
    Guid Id,
    string TipoObjetivo,
    Guid ObjetivoId,
    string Motivo,
    string? Comentario,
    string Estado,
    DateTimeOffset CreadoEn);
