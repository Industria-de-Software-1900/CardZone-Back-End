namespace Application.Features.Publicaciones.DTOs;

/// <summary>
/// Reemplaza los datos, fotos y precio del anuncio. La categoría no se puede cambiar.
/// </summary>
public record EditarPublicacionRequest(
    string Titulo,
    string? Descripcion,
    short CategoriaId,
    string CondicionDeclarada,
    DetalleTcgRequest? DetalleTcg,
    DetalleVideojuegoRequest? DetalleVideojuego,
    IReadOnlyList<FotoPublicacionRequest>? Fotos,
    decimal? Precio,
    string Modalidad,
    IReadOnlyList<string>? MetodosPago,
    IReadOnlyList<string>? TipoEntrega,
    decimal CostoEnvio,
    string Ciudad) : IDatosPublicacion;
