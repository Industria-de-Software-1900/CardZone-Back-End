namespace CardZone.Contracts.Publicaciones;

/// <summary>
/// Tarjeta resumida de un anuncio para listados (portada Explorar, HU-03.1).
/// Condicion es la verificada si existe; si no, la declarada. Precio es null en publicaciones solo Trade.
/// </summary>
public record TarjetaPublicacionDto(
    Guid Id,
    string Titulo,
    decimal? Precio,
    string Modalidad,
    string? FotoUrl,
    string Condicion,
    string Ciudad,
    bool Verificada);
