using Application.Features.Verificaciones.DTOs;

namespace Application.Features.Publicaciones.DTOs;

/// <param name="Verificacion">HU-04.2: estado de la última verificación; null si nunca se pidió.</param>
public record MiPublicacionResumenDto(
    Guid Id,
    string Titulo,
    decimal? Precio,
    string Modalidad,
    string Estado,
    string CondicionDeclarada,
    string? FotoPrincipal,
    int Vistas,
    DateTimeOffset CreadoEn,
    DateTimeOffset ActualizadoEn,
    EstadoVerificacionDto? Verificacion = null);
