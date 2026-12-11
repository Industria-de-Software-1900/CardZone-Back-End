namespace Core.Entities;

/// <summary>
/// Publicación guardada como favorita por un usuario (tabla lista_deseos, HU-03.4).
/// </summary>
public class ElementoListaDeseos
{
    public Guid UsuarioId { get; private set; }
    public Guid PublicacionId { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    private ElementoListaDeseos() { }

    public static ElementoListaDeseos Crear(Guid usuarioId, Guid publicacionId, DateTimeOffset ahora) => new()
    {
        UsuarioId = usuarioId,
        PublicacionId = publicacionId,
        CreadoEn = ahora
    };
}
