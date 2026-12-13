namespace Core.Entities;

/// <summary>
/// Tabla conversacion: una por publicación y comprador. HU-07.2 la abre (o reutiliza) al hacer una oferta;
/// el chat (HU-07.1) agrega los mensajes.
/// </summary>
public class Conversacion
{
    public Guid Id { get; set; }
    public Guid PublicacionId { get; set; }
    public Guid CompradorId { get; set; }
    public Guid VendedorId { get; set; }
    public DateTimeOffset CreadoEn { get; set; }

    public static Conversacion Crear(Guid publicacionId, Guid compradorId, Guid vendedorId, DateTimeOffset ahora) => new()
    {
        Id = Guid.NewGuid(),
        PublicacionId = publicacionId,
        CompradorId = compradorId,
        VendedorId = vendedorId,
        CreadoEn = ahora
    };

    public bool Participa(Guid usuarioId) => usuarioId == CompradorId || usuarioId == VendedorId;
}
