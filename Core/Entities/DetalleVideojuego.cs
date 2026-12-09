namespace Core.Entities;

public class DetalleVideojuego
{
    public Guid PublicacionId { get; set; }
    public short PlataformaId { get; set; }
    public string Region { get; set; } = string.Empty;
    public string? ContenidoCaja { get; set; }

    public Publicacion? Publicacion { get; set; }
}
