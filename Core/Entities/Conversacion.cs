namespace Core.Entities;

/// <summary>Mapeo parcial de la tabla conversacion (solo lectura, HU-10.2); HU-07.1 lo completa.</summary>
public class Conversacion
{
    public Guid Id { get; set; }
    public Guid PublicacionId { get; set; }
    public Guid CompradorId { get; set; }
    public Guid VendedorId { get; set; }
}
