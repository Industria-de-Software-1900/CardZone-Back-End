namespace Application.Features.Deseos.DTOs;

/// <summary>
/// Publicación en la lista de deseos. Disponible es false si ya no está Activa (vendida, pausada, en negociación):
/// el deseo se conserva para que el usuario la siga viendo.
/// </summary>
public record DeseoDto(
    Guid PublicacionId,
    string Titulo,
    decimal? Precio,
    string Modalidad,
    string Estado,
    bool Disponible,
    string? FotoUrl,
    DateTimeOffset AgregadoEn);

/// <summary>Paginación de GET /deseos.</summary>
public record ListarDeseosQuery
{
    public int Pagina { get; init; } = 1;
    public int TamanoPagina { get; init; } = 20;
}
