using System.Net;
using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using Microsoft.Extensions.Options;

namespace Infrastructure.Notifications;

/// <summary>Canal Correo: manda la notificación por IServicioCorreo con un botón al enlace interno.</summary>
public class EnviadorNotificacionCorreo : IEnviadorNotificacion
{
    private readonly IServicioCorreo _correo;
    private readonly string _frontendBaseUrl;

    public EnviadorNotificacionCorreo(IServicioCorreo correo, IOptions<RecuperacionContrasenaOptions> opciones)
    {
        _correo = correo;
        _frontendBaseUrl = opciones.Value.FrontendBaseUrl.TrimEnd('/');
    }

    public string Canal => CanalesNotificacion.Correo;

    public Task EnviarAsync(
        Notificacion notificacion,
        DestinatarioNotificacion destinatario,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(destinatario.Correo))
            return Task.CompletedTask;

        return _correo.EnviarCorreoAsync(
            destinatario.Correo,
            $"{notificacion.Titulo} · CardZone",
            CrearCuerpo(notificacion, destinatario),
            cancellationToken);
    }

    public string CrearCuerpo(Notificacion notificacion, DestinatarioNotificacion destinatario)
    {
        var boton = notificacion.Enlace is null
            ? string.Empty
            : $"""
              <p style="margin: 24px 0;">
                  <a href="{WebUtility.HtmlEncode(_frontendBaseUrl + notificacion.Enlace)}"
                     style="background-color: #0799F5; color: #080A0D; font-weight: bold; padding: 12px 20px; text-decoration: none; border-radius: 6px;">
                      Ver en CardZone
                  </a>
              </p>
              """;

        return $"""
            <div style="font-family: Montserrat, Arial, sans-serif; background-color: #080A0D; color: #FFFFFF; padding: 24px; border-radius: 8px;">
                <h2 style="color: #0799F5; margin-top: 0;">{WebUtility.HtmlEncode(notificacion.Titulo)}</h2>
                <p>Hola <strong>{WebUtility.HtmlEncode(destinatario.NombreUsuario)}</strong>,</p>
                <p>{WebUtility.HtmlEncode(notificacion.Texto)}</p>
                {boton}
                <p style="font-size: 13px; color: #9CA3AF;">Puedes elegir qué avisos recibir por correo en tus preferencias de notificaciones.</p>
            </div>
            """;
    }
}
