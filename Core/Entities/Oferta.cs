namespace Core.Entities;

/// <summary>Mapeo parcial de la tabla oferta (solo lectura, HU-10.2); HU-07.2 lo completa.</summary>
public class Oferta
{
    public Guid Id { get; set; }
    public Guid ConversacionId { get; set; }
    public Guid AutorId { get; set; }
    public string Estado { get; set; } = string.Empty;
}
