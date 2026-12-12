namespace Core.Entities;

/// <summary>[DB] HU-05.2: registro de solo inserción de cada cambio (o evento) de estado de un pedido.</summary>
public class HistorialEstadoPedido
{
    private HistorialEstadoPedido() { }

    public long Id { get; private set; }
    public Guid PedidoId { get; private set; }
    public string? EstadoAnterior { get; private set; }
    public string EstadoNuevo { get; private set; } = string.Empty;
    public Guid? UsuarioId { get; private set; }
    public string? Nota { get; private set; }
    public DateTimeOffset Fecha { get; private set; }

    public static HistorialEstadoPedido Crear(
        Guid pedidoId,
        string? estadoAnterior,
        string estadoNuevo,
        Guid? usuarioId,
        string? nota,
        DateTimeOffset fecha) => new()
    {
        PedidoId = pedidoId,
        EstadoAnterior = estadoAnterior,
        EstadoNuevo = estadoNuevo,
        UsuarioId = usuarioId,
        Nota = nota,
        Fecha = fecha
    };
}
