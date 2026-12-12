namespace Core.Entities;

/// <summary>
/// Mapeo parcial de la tabla pedido (solo lectura); HU-05.1 lo completa.
/// </summary>
public class Pedido
{
    public Guid Id { get; set; }
    public Guid PublicacionId { get; set; }
    public Guid CompradorId { get; set; }
    public Guid VendedorId { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string MetodoPago { get; set; } = string.Empty;

    /// <summary>Columna GENERATED ALWAYS (precio + costo_entrega): solo lectura.</summary>
    public decimal Total { get; private set; }

    public DateTimeOffset CreadoEn { get; set; }
}
