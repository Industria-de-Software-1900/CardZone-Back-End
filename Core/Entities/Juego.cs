namespace Core.Entities;

public class Juego
{
    public short Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}
