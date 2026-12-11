namespace CardZone.Contracts.Publicaciones;

/// <summary>
/// Fotos subidas en el mismo orden en que se enviaron (Orden 1..4), listas para el fotos[] de POST /publicaciones.
/// </summary>
public record FotosSubidasResponse(IReadOnlyList<FotoSubidaDto> Fotos);

public record FotoSubidaDto(short Orden, string Url);
