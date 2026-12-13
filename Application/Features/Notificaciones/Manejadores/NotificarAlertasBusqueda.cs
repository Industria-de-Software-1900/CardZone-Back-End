using Application.Common.Interfaces;
using Application.Features.Alertas.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Events;

namespace Application.Features.Notificaciones.Manejadores;

/// <summary>
/// HU-03.4: avisa a los usuarios con una alerta activa que coincide con la publicación recién activada
/// (una notificación por usuario aunque coincidan varias de sus alertas). Respeta sus preferencias por canal.
/// </summary>
public class NotificarAlertasBusqueda : IManejadorEvento<PublicacionActivada>
{
    private const int LongitudMaximaTituloEnTexto = 120;

    private readonly IAlertasCoincidentesReadRepository _coincidencias;
    private readonly INotificacionService _notificaciones;

    public NotificarAlertasBusqueda(IAlertasCoincidentesReadRepository coincidencias, INotificacionService notificaciones)
    {
        _coincidencias = coincidencias;
        _notificaciones = notificaciones;
    }

    public async Task ManejarAsync(PublicacionActivada evento, CancellationToken cancellationToken = default)
    {
        var usuarios = await _coincidencias.ListarUsuariosAsync(evento.PublicacionId, cancellationToken);

        var titulo = evento.Titulo.Length > LongitudMaximaTituloEnTexto
            ? evento.Titulo[..(LongitudMaximaTituloEnTexto - 1)] + "…"
            : evento.Titulo;

        foreach (var usuarioId in usuarios)
        {
            await _notificaciones.NotificarAsync(new SolicitudNotificacion(
                usuarioId,
                TiposNotificacion.AlertaBusqueda,
                "Nueva publicación para tu alerta",
                $"«{titulo}» coincide con una de tus alertas de búsqueda.",
                EnlacesNotificacion.Publicacion(evento.PublicacionId)), cancellationToken);
        }
    }
}
