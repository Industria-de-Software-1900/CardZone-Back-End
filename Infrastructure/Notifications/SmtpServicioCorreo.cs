using System;
using System.Net;
using System.Net.Mail;
using Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Notifications;

public class SmtpServicioCorreo : IServicioCorreo
{
    private readonly CorreoOptions _options;
    private readonly ILogger<SmtpServicioCorreo> _logger;

    public SmtpServicioCorreo(
        IOptions<CorreoOptions> options,
        ILogger<SmtpServicioCorreo> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task EnviarRecuperacionContrasenaAsync(
        string correoDestino,
        string nombreUsuario,
        string enlaceRestablecimiento,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.SmtpHost))
        {
            _logger.LogWarning(
                "[DEV - CORREO SIMULADO] Para: {Correo} | Usuario: {Usuario} | Enlace (expira en 1h): {Enlace}",
                correoDestino,
                nombreUsuario,
                enlaceRestablecimiento);
            return;
        }

        using var cliente = new SmtpClient(_options.SmtpHost, _options.SmtpPort)
        {
            EnableSsl = _options.UsarSsl,
            Credentials = new NetworkCredential(_options.SmtpUsuario, _options.SmtpContrasena)
        };

        var cuerpoHtml = $"""
            <div style="font-family: Montserrat, Arial, sans-serif; background-color: #080A0D; color: #FFFFFF; padding: 24px; border-radius: 8px;">
                <h2 style="color: #0799F5; margin-top: 0;">Recuperación de contraseña · CardZone</h2>
                <p>Hola <strong>{WebUtility.HtmlEncode(nombreUsuario)}</strong>,</p>
                <p>Recibimos una solicitud para restablecer la contraseña de tu cuenta. Haz clic en el siguiente botón para crear una nueva:</p>
                <p style="margin: 24px 0;">
                    <a href="{enlaceRestablecimiento}"
                       style="background-color: #0799F5; color: #080A0D; font-weight: bold; padding: 12px 20px; text-decoration: none; border-radius: 6px;">
                        Restablecer contraseña
                    </a>
                </p>
                <p style="font-size: 13px; color: #9CA3AF;">Este enlace es de un solo uso y expirará en <strong>1 hora</strong>. Si no solicitaste este cambio, ignora este mensaje.</p>
            </div>
            """;

        using var mensaje = new MailMessage
        {
            From = new MailAddress(_options.RemitenteCorreo, _options.RemitenteNombre),
            Subject = "Restablece tu contraseña en CardZone",
            Body = cuerpoHtml,
            IsBodyHtml = true
        };
        mensaje.To.Add(correoDestino);

        await cliente.SendMailAsync(mensaje, cancellationToken);
    }

    public async Task EnviarCorreoAsync(
        string correoDestino,
        string asunto,
        string cuerpoHtml,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.SmtpHost))
        {
            // Sin SMTP configurado el cuerpo va al log: es la única forma de ver el código de verificación.
            _logger.LogWarning(
                "[DEV - CORREO SIMULADO] Para: {Correo} | Asunto: {Asunto} | Cuerpo: {Cuerpo}",
                correoDestino,
                asunto,
                cuerpoHtml);
            return;
        }

        using var cliente = new SmtpClient(_options.SmtpHost, _options.SmtpPort)
        {
            EnableSsl = _options.UsarSsl,
            Credentials = new NetworkCredential(_options.SmtpUsuario, _options.SmtpContrasena)
        };

        using var mensaje = new MailMessage
        {
            From = new MailAddress(_options.RemitenteCorreo, _options.RemitenteNombre),
            Subject = asunto,
            Body = cuerpoHtml,
            IsBodyHtml = true
        };
        mensaje.To.Add(correoDestino);

        await cliente.SendMailAsync(mensaje, cancellationToken);
    }
}
