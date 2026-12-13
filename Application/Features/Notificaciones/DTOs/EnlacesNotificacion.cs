namespace Application.Features.Notificaciones.DTOs;

/// <summary>Rutas internas de la app que llevan las notificaciones (las abre el front y el push de HU-14.2).</summary>
public static class EnlacesNotificacion
{
    public const string PrefijoPedido = "/pedidos/";

    public const string PrefijoPublicacion = "/publicaciones/";

    public static string Pedido(Guid pedidoId) => PrefijoPedido + pedidoId;

    public static string Publicacion(Guid publicacionId) => PrefijoPublicacion + publicacionId;

    public const string PrefijoConversacion = "/conversaciones/";

    public static string Conversacion(Guid conversacionId) => PrefijoConversacion + conversacionId;
}
