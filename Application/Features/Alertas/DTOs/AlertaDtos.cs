namespace Application.Features.Alertas.DTOs;

/// <summary>
/// Nueva alerta de búsqueda. Categoria es el código (p. ej. cartas-tcg); Condicion son códigos de la guía de esa
/// categoría. Hace falta al menos un criterio (texto, categoría, condición, ciudad o precio máximo).
/// </summary>
public record CrearAlertaRequest(
    string? Texto,
    string? Categoria,
    IReadOnlyList<string>? Condicion,
    string? Ciudad,
    decimal? PrecioMaximo);

/// <summary>Activa o pausa la alerta.</summary>
public record CambiarEstadoAlertaRequest(bool Activa);

public record AlertaDto(
    Guid Id,
    string? Texto,
    string? Categoria,
    IReadOnlyList<string> Condicion,
    string? Ciudad,
    decimal? PrecioMaximo,
    bool Activa,
    DateTimeOffset CreadoEn);
