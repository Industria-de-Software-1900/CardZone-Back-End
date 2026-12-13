namespace Core.Constants;

/// <summary>Valores de notificacion.tipo y preferencia_notificacion.tipo (varchar(30)).</summary>
public static class TiposNotificacion
{
    // Pagos (obligatorios, EP-14)
    public const string ComprobanteEnviado = "ComprobanteEnviado";
    public const string PagoConfirmado = "PagoConfirmado";
    public const string PagoRechazado = "PagoRechazado";
    /// <summary>HU-10.1: alerta para moderación cuando el vendedor no responde un comprobante en 48 h.</summary>
    public const string PagoSinRespuesta = "PagoSinRespuesta";

    // Seguridad (obligatorios, EP-14)
    public const string ContrasenaRestablecida = "ContrasenaRestablecida";

    // Configurables por el usuario
    public const string MensajeNuevo = "MensajeNuevo";
    public const string OfertaRecibida = "OfertaRecibida";
    public const string OfertaAceptada = "OfertaAceptada";
    public const string PedidoActualizado = "PedidoActualizado";
    public const string PedidoCompletado = "PedidoCompletado";
    public const string DisputaAbierta = "DisputaAbierta";
    public const string AlertaBusqueda = "AlertaBusqueda";
    /// <summary>HU-04.2: resultado de la verificación de un artículo.</summary>
    public const string VerificacionResuelta = "VerificacionResuelta";
}
