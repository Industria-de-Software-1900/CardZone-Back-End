namespace Application.Features.Catalogos.DTOs;

public record CatalogosPublicacionResponse(
    IReadOnlyList<CategoriaDto> Categorias,
    IReadOnlyList<ItemCatalogoDto> Juegos,
    IReadOnlyList<ItemCatalogoDto> Plataformas,
    IReadOnlyList<string> Idiomas,
    IReadOnlyList<string> Regiones,
    IReadOnlyDictionary<string, IReadOnlyList<CondicionDto>> GuiaCondiciones);
