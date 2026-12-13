using Core.Constants;
using Core.Exceptions;

namespace Core.Entities;

/// <summary>
/// Tabla transaccion: pagos entre usuarios y cobros de CARDZONE. HU-10.1 usa el concepto Pedido
/// (pago por transferencia con comprobante que el vendedor confirma o rechaza).
/// La columna moneda queda con su DEFAULT 'HNL'.
/// </summary>
public class Transaccion
{
    private Transaccion() { }

    public Guid Id { get; private set; }
    /// <summary>Quien paga (en un pedido, el comprador).</summary>
    public Guid UsuarioId { get; private set; }
    public Guid? PedidoId { get; private set; }
    public string Concepto { get; private set; } = string.Empty;
    public decimal Monto { get; private set; }
    public string Metodo { get; private set; } = string.Empty;
    public string Estado { get; private set; } = string.Empty;
    public string? ComprobanteUrl { get; private set; }
    public DateTimeOffset CreadaEn { get; private set; }
    public DateTimeOffset? ConfirmadaEn { get; private set; }
    public Guid? ConfirmadaPor { get; private set; }

    /// <summary>El comprador sube su comprobante: queda esperando la decisión del vendedor.</summary>
    public static Transaccion CrearPagoConComprobante(Pedido pedido, string comprobanteUrl, DateTimeOffset ahora)
    {
        if (string.IsNullOrWhiteSpace(comprobanteUrl))
            throw new DomainException("El comprobante es obligatorio.");

        return new Transaccion
        {
            Id = Guid.NewGuid(),
            UsuarioId = pedido.CompradorId,
            PedidoId = pedido.Id,
            Concepto = EstadosTransaccion.ConceptoPedido,
            Monto = pedido.Total,
            Metodo = pedido.MetodoPago,
            Estado = EstadosTransaccion.ComprobanteEnviado,
            ComprobanteUrl = comprobanteUrl,
            CreadaEn = ahora
        };
    }

    /// <summary>
    /// Cobro de CARDZONE por destacar una publicación (HU-11.1). Con comprobante queda esperando que un
    /// administrador lo confirme (HU-15.1); sin él, Pendiente.
    /// </summary>
    public static Transaccion CrearCobroDestacado(
        Guid usuarioId, decimal monto, string metodo, string? comprobanteUrl, DateTimeOffset ahora)
    {
        if (monto <= 0)
            throw new DomainException("El monto del destacado debe ser mayor que cero.");

        return new Transaccion
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Concepto = EstadosTransaccion.ConceptoDestacado,
            Monto = monto,
            Metodo = metodo,
            Estado = string.IsNullOrWhiteSpace(comprobanteUrl)
                ? EstadosTransaccion.Pendiente
                : EstadosTransaccion.ComprobanteEnviado,
            ComprobanteUrl = comprobanteUrl,
            CreadaEn = ahora
        };
    }

    public bool EstaEsperandoDecision => Estado == EstadosTransaccion.ComprobanteEnviado;

    /// <summary>Bloquea un nuevo comprobante mientras haya uno en revisión o el pago ya esté confirmado.</summary>
    public bool ImpideNuevoComprobante =>
        Estado is EstadosTransaccion.ComprobanteEnviado or EstadosTransaccion.Confirmada;

    public bool EsDestacado => Concepto == EstadosTransaccion.ConceptoDestacado;

    /// <summary>
    /// HU-15.1: un administrador confirma un cobro de CARDZONE (p. ej. un destacado) pagado por transferencia,
    /// con o sin comprobante subido.
    /// </summary>
    public void ConfirmarPorAdministrador(Guid adminId, DateTimeOffset ahora)
    {
        if (Estado is not (EstadosTransaccion.Pendiente or EstadosTransaccion.ComprobanteEnviado))
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.EstadoInvalido,
                $"La transacción no se puede confirmar; está en estado {Estado}.");
        }

        Estado = EstadosTransaccion.Confirmada;
        ConfirmadaEn = ahora;
        ConfirmadaPor = adminId;
    }

    public void Confirmar(Guid vendedorId, DateTimeOffset ahora)
    {
        ValidarEsperandoDecision("confirmar");
        Estado = EstadosTransaccion.Confirmada;
        ConfirmadaEn = ahora;
        ConfirmadaPor = vendedorId;
    }

    /// <summary>Rechazado: el pedido no avanza (EP-10) y el comprador puede subir otro comprobante.</summary>
    public void Rechazar()
    {
        ValidarEsperandoDecision("rechazar");
        Estado = EstadosTransaccion.Rechazada;
    }

    private void ValidarEsperandoDecision(string accion)
    {
        if (!EstaEsperandoDecision)
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.EstadoInvalido,
                $"No hay un comprobante pendiente que {accion}; el pago está en estado {Estado}.");
        }
    }
}
