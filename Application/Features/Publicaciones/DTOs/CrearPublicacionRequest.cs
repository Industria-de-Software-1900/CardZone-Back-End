namespace Application.Features.Publicaciones.DTOs;

public record CrearPublicacionRequest(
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
    string Ciudad) : IDatosCategoriaPublicacion;
