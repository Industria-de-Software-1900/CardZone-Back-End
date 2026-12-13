using Core.Constants;
using Core.Exceptions;
using Core.Rules;

namespace Core.Entities;

/// <summary>
/// Tabla pedido. HU-05.1 lo crea (precio publicado o de una oferta aceptada); HU-10.1 agrega el paso a Pagado.
/// </summary>
public class Pedido
{
    public Guid Id { get; set; }
    public Guid PublicacionId { get; set; }
    public Guid CompradorId { get; set; }
    public Guid VendedorId { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string MetodoPago { get; set; } = string.Empty;
    public Guid? OfertaId { get; set; }
    public decimal Precio { get; set; }
    public decimal CostoEntrega { get; set; }
    public string TipoEntrega { get; set; } = string.Empty;
    public string? PuntoEncuentro { get; set; }

    /// <summary>Columna GENERATED ALWAYS (precio + costo_entrega): solo lectura, nunca se persiste.</summary>
    public decimal Total { get; init; }

    public DateTimeOffset CreadoEn { get; set; }
    public DateTimeOffset ActualizadoEn { get; set; }

    /// <summary>Precio + costo de entrega, calculado en el back (la columna total lo repite en la BD).</summary>
    public decimal TotalCalculado => Precio + CostoEntrega;

    public const string NotaPedidoCreado = "Pedido creado";

    /// <summary>
    /// HU-05.1: pedido Pendiente sobre una publicación ya reservada. El precio es el publicado o el de la
    /// oferta aceptada (HU-07.2); el punto de encuentro solo aplica a la entrega en persona.
    /// </summary>
    public static Pedido Crear(
        Publicacion publicacion,
        Guid compradorId,
        decimal precio,
        Guid? ofertaId,
        string metodoPago,
        string tipoEntrega,
        string? puntoEncuentro,
        DateTimeOffset ahora)
    {
        if (precio <= 0)
            throw new DomainException("El precio del pedido debe ser mayor que cero.");

        if (!ReglasCheckout.EntregaCompatible(metodoPago, tipoEntrega))
            throw new DomainException($"El pago {metodoPago} no se puede combinar con la entrega {tipoEntrega}.");

        var enPersona = tipoEntrega == TiposEntregaPublicacion.EnPersona;
        if (enPersona && string.IsNullOrWhiteSpace(puntoEncuentro))
            throw new DomainException("La entrega en persona necesita un punto de encuentro.");

        return new Pedido
        {
            Id = Guid.NewGuid(),
            PublicacionId = publicacion.Id,
            CompradorId = compradorId,
            VendedorId = publicacion.VendedorId,
            OfertaId = ofertaId,
            Precio = precio,
            CostoEntrega = ReglasCheckout.CostoEntrega(tipoEntrega, publicacion.CostoEnvio),
            MetodoPago = metodoPago,
            TipoEntrega = tipoEntrega,
            PuntoEncuentro = enPersona ? puntoEncuentro!.Trim() : null,
            Estado = EstadosPedido.Pendiente,
            CreadoEn = ahora,
            ActualizadoEn = ahora
        };
    }

    /// <summary>Primer registro del historial: sin estado anterior → Pendiente.</summary>
    public HistorialEstadoPedido RegistrarCreacion() =>
        HistorialEstadoPedido.Crear(Id, null, Estado, CompradorId, NotaPedidoCreado, CreadoEn);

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
