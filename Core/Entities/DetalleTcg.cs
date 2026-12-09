namespace Core.Entities;

public class DetalleTcg
{
    public Guid PublicacionId { get; set; }
    public short JuegoId { get; set; }
    public string SetEdicion { get; set; } = string.Empty;
    public string? NumeroCarta { get; set; }
    public string Idioma { get; set; } = string.Empty;
    public bool Graduada { get; set; }

    public Publicacion? Publicacion { get; set; }
}
