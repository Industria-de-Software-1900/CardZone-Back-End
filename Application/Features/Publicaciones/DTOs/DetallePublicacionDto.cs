namespace Application.Features.Publicaciones.DTOs;

public record DetallePublicacionDto(
    Guid Id,
    string Titulo,
    string? Descripcion,
    string Estado,
    CategoriaPublicacionDto Categoria,
    string CondicionDeclarada,
    string? CondicionVerificada,
    decimal? Precio,
    string Modalidad,
    IReadOnlyList<string> MetodosPago,
    IReadOnlyList<string> TipoEntrega,
    decimal CostoEnvio,
    string Ciudad,
    int Vistas,
    DateTimeOffset CreadoEn,
    DateTimeOffset ActualizadoEn,
    IReadOnlyList<FotoDetalleDto> Fotos,
    DetalleTcgDto? DetalleTcg,
    DetalleVideojuegoDto? DetalleVideojuego,
    VendedorResumenDto Vendedor);

public record CategoriaPublicacionDto(short Id, string Codigo, string Nombre, string Tipo);

public record FotoDetalleDto(Guid Id, string Url, short Orden, bool EsReverso);

public record DetalleTcgDto(
    short JuegoId,
    string Juego,
    string SetEdicion,
    string? NumeroCarta,
    string Idioma,
    bool Graduada);

public record DetalleVideojuegoDto(
    short PlataformaId,
    string Plataforma,
    string Region,
    string? ContenidoCaja);

/// <summary>Vendedor resumido: nombre, foto, calificación y ventas.</summary>
public record VendedorResumenDto(
    Guid Id,
    string NombreUsuario,
    string? FotoUrl,
    decimal? Calificacion,
    int VentasCompletadas);
