namespace Application.Features.Publicaciones.DTOs;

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
    DateTimeOffset ActualizadoEn);
