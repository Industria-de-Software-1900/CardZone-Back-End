namespace Application.Features.Publicaciones.DTOs;

/// <summary>
/// Datos del anuncio comunes a crear y editar.
/// </summary>
public interface IDatosPublicacion : IDatosCategoriaPublicacion
{
    string Titulo { get; }
    string? Descripcion { get; }
    IReadOnlyList<FotoPublicacionRequest>? Fotos { get; }
    decimal? Precio { get; }
    string Modalidad { get; }
    IReadOnlyList<string>? MetodosPago { get; }
    IReadOnlyList<string>? TipoEntrega { get; }
    decimal CostoEnvio { get; }
    string Ciudad { get; }
}
