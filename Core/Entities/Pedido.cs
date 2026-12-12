using Core.Constants;
using Core.Exceptions;
using Core.Rules;

namespace Core.Entities;

/// <summary>
/// Mapeo parcial de la tabla pedido; HU-05.1 completa su creación. HU-10.1 agrega el paso a Pagado.
/// </summary>
public class Pedido
{
    public Guid Id { get; set; }
    public Guid PublicacionId { get; set; }
    public Guid CompradorId { get; set; }
    public Guid VendedorId { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string MetodoPago { get; set; } = string.Empty;

    /// <summary>Columna GENERATED ALWAYS (precio + costo_entrega): solo lectura, nunca se persiste.</summary>
    public decimal Total { get; init; }

    public DateTimeOffset CreadoEn { get; set; }
    public DateTimeOffset ActualizadoEn { get; set; }

    public bool EsComprador(Guid usuarioId) => CompradorId == usuarioId;

    public bool EsVendedor(Guid usuarioId) => VendedorId == usuarioId;

    /// <summary>
    /// HU-10.1: solo un pedido Pendiente pagado por transferencia recibe o decide comprobantes.
    /// </summary>
    public void ValidarPagoPorComprobante()
    {
        if (MetodoPago != MetodosPagoPublicacion.Transferencia)
        {
            throw new ReglaNegocioException(
                CodigoMetodoSinComprobante,
                "Este pedido no se paga por transferencia; no lleva comprobante.");
        }

        if (Estado != EstadosPedido.Pendiente)
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.EstadoInvalido,
                $"El pago de este pedido ya no se puede gestionar; su estado actual es {Estado}.");
        }
    }

    /// <summary>Pendiente → Pagado al confirmar el comprobante. Devuelve el registro del historial.</summary>
    public HistorialEstadoPedido MarcarPagado(Guid usuarioId, DateTimeOffset ahora)
    {
        ValidarPagoPorComprobante();

        var anterior = Estado;
        Estado = EstadosPedido.Pagado;
        ActualizadoEn = ahora;
        return HistorialEstadoPedido.Crear(Id, anterior, Estado, usuarioId, NotaComprobanteConfirmado, ahora);
    }

    /// <summary>
    /// Comprobante rechazado: el pedido sigue Pendiente (EP-10). Se deja constancia y el motivo en el historial.
    /// </summary>
    public HistorialEstadoPedido RegistrarPagoRechazado(Guid usuarioId, string? motivo, DateTimeOffset ahora)
    {
        ValidarPagoPorComprobante();

        ActualizadoEn = ahora;
        return HistorialEstadoPedido.Crear(Id, Estado, Estado, usuarioId, NotaRechazoPago.Crear(motivo), ahora);
    }

    public const string CodigoMetodoSinComprobante = "METODO_SIN_COMPROBANTE";
    public const string NotaComprobanteConfirmado = "Comprobante confirmado";
}
