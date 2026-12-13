using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Events;

namespace Application.Features.Notificaciones.Manejadores;

/// <summary>HU-04.2: avisa al vendedor el resultado de la verificación de su publicación.</summary>
public class NotificarVerificacionResuelta : IManejadorEvento<VerificacionResuelta>
{
    private const int LongitudMaximaTexto = 300;

    private readonly INotificacionService _notificaciones;

    public NotificarVerificacionResuelta(INotificacionService notificaciones)
    {
        _notificaciones = notificaciones;
    }

    public Task ManejarAsync(VerificacionResuelta evento, CancellationToken cancellationToken = default)
    {
        var (titulo, texto) = evento.Autentico
            ? ("Tu artículo fue verificado", $"«{evento.Titulo}» pasó la verificación y ya muestra su condición verificada.")
            : ("Tu artículo no pasó la verificación", $"«{evento.Titulo}» no pasó la verificación. Motivo: {evento.Motivo}");

        if (texto.Length > LongitudMaximaTexto)
            texto = texto[..(LongitudMaximaTexto - 1)] + "…";

        return _notificaciones.NotificarAsync(new SolicitudNotificacion(
            evento.VendedorId,
            TiposNotificacion.VerificacionResuelta,
            titulo,
            texto,
            EnlacesNotificacion.Publicacion(evento.PublicacionId)), cancellationToken);
    }
}
