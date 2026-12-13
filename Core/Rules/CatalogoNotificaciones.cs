using Core.Constants;
using Core.Exceptions;

namespace Core.Rules;

/// <summary>
/// Tipos de notificación que conoce la app. EP-14: los avisos de pagos y de seguridad son obligatorios,
/// se envían por todos los canales y el usuario no puede desactivarlos.
/// </summary>
public static class CatalogoNotificaciones
{
    public const string CodigoPreferenciaObligatoria = "PREFERENCIA_OBLIGATORIA";

    /// <param name="EnPreferencias">false para avisos internos (moderación) que no se muestran al usuario.</param>
    public record TipoNotificacion(string Tipo, string Descripcion, bool Obligatoria, bool EnPreferencias = true);

    public static readonly IReadOnlyList<TipoNotificacion> Tipos =
    [
        new(TiposNotificacion.MensajeNuevo, "Mensajes nuevos en tus conversaciones", false),
        new(TiposNotificacion.OfertaRecibida, "Ofertas que recibes por tus publicaciones", false),
        new(TiposNotificacion.OfertaAceptada, "Respuestas a las ofertas que haces", false),
        new(TiposNotificacion.PedidoActualizado, "Cambios de estado de tus pedidos", false),
        new(TiposNotificacion.PedidoCompletado, "Pedidos completados", false),
        new(TiposNotificacion.DisputaAbierta, "Disputas abiertas en tus pedidos", false),
        new(TiposNotificacion.AlertaBusqueda, "Alertas de búsqueda", false),
        new(TiposNotificacion.VerificacionResuelta, "Resultados de la verificación de tus artículos", false),
        new(TiposNotificacion.ComprobanteEnviado, "Comprobantes de pago por revisar", true),
        new(TiposNotificacion.PagoConfirmado, "Pagos confirmados", true),
        new(TiposNotificacion.PagoRechazado, "Comprobantes rechazados", true),
        new(TiposNotificacion.ContrasenaRestablecida, "Cambios de contraseña", true),
        new(TiposNotificacion.PagoSinRespuesta, "Pagos sin respuesta del vendedor (moderación)", true, EnPreferencias: false)
    ];

    private static readonly Dictionary<string, TipoNotificacion> PorTipo =
        Tipos.ToDictionary(t => t.Tipo, StringComparer.Ordinal);

    public static bool Existe(string? tipo) => tipo is not null && PorTipo.ContainsKey(tipo);

    /// <summary>Un tipo desconocido se trata como obligatorio: ante la duda, se avisa.</summary>
    public static bool EsObligatoria(string tipo) => !PorTipo.TryGetValue(tipo, out var info) || info.Obligatoria;

    /// <summary>EP-14: no se puede desactivar ningún canal de un aviso obligatorio.</summary>
    public static void ValidarDesactivable(string tipo, string canal)
    {
        if (EsObligatoria(tipo))
        {
            throw new ReglaNegocioException(
                CodigoPreferenciaObligatoria,
                $"Los avisos de pagos y seguridad no se pueden desactivar ({tipo}, {canal}).");
        }
    }
}
