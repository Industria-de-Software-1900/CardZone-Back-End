using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Validators;
using Core.Constants;
using Core.Rules;

namespace Application.Features.Pagos.Services;

/// <summary>DatosPagoPedido → PagoPedidoResponse, visto por el comprador o el vendedor.</summary>
public static class MapeoPago
{
    private const string NombrePorDefecto = "comprobante";

    private static readonly Dictionary<string, string> ContentTypePorExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = ValidadorArchivoComprobante.ContentTypePdf,
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg"
    };

    /// <summary>"comprador", "vendedor" o null si el usuario no participa en el pedido.</summary>
    public static string? RolDe(DatosPagoPedido datos, Guid usuarioId)
    {
        if (datos.CompradorId == usuarioId) return RolesPedido.Comprador;
        if (datos.VendedorId == usuarioId) return RolesPedido.Vendedor;
        return null;
    }

    public static PagoPedidoResponse AResponse(DatosPagoPedido datos, string rol)
    {
        var estado = EstadoPago(datos.EstadoTransaccion);

        var comprobante = estado != EstadosPagoPedido.PendienteComprobante
                          && !string.IsNullOrWhiteSpace(datos.ComprobanteUrl)
                          && datos.ComprobanteSubidoEn is { } subidoEn
            ? AComprobante(datos.ComprobanteUrl, subidoEn)
            : null;

        var venceEn = estado == EstadosPagoPedido.ComprobanteEnviado && datos.ComprobanteSubidoEn is { } enviadoEn
            ? PlazoConfirmacionPago.VenceEn(enviadoEn)
            : (DateTimeOffset?)null;

        var motivoRechazo = estado == EstadosPagoPedido.Rechazado
            ? NotaRechazoPago.ExtraerMotivo(datos.NotaUltimoRechazo)
            : null;

        return new PagoPedidoResponse(datos.PedidoId, rol, datos.Total, estado, comprobante, venceEn, motivoRechazo);
    }

    public static string EstadoPago(string? estadoTransaccion) => estadoTransaccion switch
    {
        EstadosTransaccion.ComprobanteEnviado => EstadosPagoPedido.ComprobanteEnviado,
        EstadosTransaccion.Confirmada => EstadosPagoPedido.Confirmado,
        EstadosTransaccion.Rechazada => EstadosPagoPedido.Rechazado,
        EstadosTransaccion.Reembolsada => EstadosPagoPedido.Reembolsado,
        _ => EstadosPagoPedido.PendienteComprobante // sin pago o transaccion Pendiente
    };

    private static ComprobantePagoDto AComprobante(string url, DateTimeOffset subidoEn)
    {
        var ruta = Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.AbsolutePath : url.Split('?', '#')[0];
        var nombre = Path.GetFileName(ruta);
        var extension = Path.GetExtension(ruta);
        var tipo = ContentTypePorExtension.GetValueOrDefault(extension, "application/octet-stream");

        return new ComprobantePagoDto(url, tipo, string.IsNullOrWhiteSpace(nombre) ? NombrePorDefecto : nombre, subidoEn);
    }
}
