namespace Core.Entities;

/// <summary>Mapeo parcial de la tabla transaccion (solo lectura, HU-10.2); HU-10.1 lo completa.</summary>
public class Transaccion
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public Guid? PedidoId { get; set; }
    public string Concepto { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}
