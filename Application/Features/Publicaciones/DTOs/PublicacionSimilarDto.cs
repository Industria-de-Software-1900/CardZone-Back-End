namespace Application.Features.Publicaciones.DTOs;

public record PublicacionSimilarDto(
    Guid Id,
    string Titulo,
    decimal? Precio,
    string Modalidad,
    string CondicionDeclarada,
    string? CondicionVerificada,
    string Ciudad,
    string? FotoPortadaUrl,
    DateTimeOffset CreadoEn);

/// <summary>Datos mínimos de una publicación para decidir visibilidad y buscar similares.</summary>
public record CriterioSimilaresDto(
    Guid Id,
    Guid VendedorId,
    string Estado,
    short? JuegoId,
    short? PlataformaId);
