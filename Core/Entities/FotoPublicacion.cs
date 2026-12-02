namespace Core.Entities;

public class FotoPublicacion
{
    public Guid Id { get; set; }
    public Guid PublicacionId { get; set; }
    public string Url { get; set; } = string.Empty;
    public int Orden { get; set; }

    public Publicacion Publicacion { get; set; } = null!;
}
