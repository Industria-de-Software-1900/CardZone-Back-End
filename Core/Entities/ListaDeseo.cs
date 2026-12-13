namespace Core.Entities;

/// <summary>Tabla lista_deseos (HU-03.4): una publicación guardada por un usuario (clave: usuario + publicación).</summary>
public class ListaDeseo
{
    private ListaDeseo() { }

    public Guid UsuarioId { get; private set; }
    public Guid PublicacionId { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    public static ListaDeseo Crear(Guid usuarioId, Guid publicacionId, DateTimeOffset ahora) => new()
    {
        UsuarioId = usuarioId,
        PublicacionId = publicacionId,
        CreadoEn = ahora
    };
}
