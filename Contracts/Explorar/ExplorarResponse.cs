using CardZone.Contracts.Publicaciones;

namespace CardZone.Contracts.Explorar;

/// <summary>
/// Portada Explorar: secciones en el orden en que se muestran.
/// </summary>
public record ExplorarResponse(IReadOnlyList<SeccionExplorarDto> Secciones);

public record SeccionExplorarDto(
    string Clave,
    string Titulo,
    IReadOnlyList<TarjetaPublicacionDto> Publicaciones);
