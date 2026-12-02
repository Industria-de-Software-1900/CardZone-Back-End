using System;
using Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Notifications;

public class SimuladorServicioCorreo : IServicioCorreo
{
    private readonly ILogger<SimuladorServicioCorreo> _logger;

    public SimuladorServicioCorreo(ILogger<SimuladorServicioCorreo> logger)
    {
        _logger = logger;
    }

    public Task EnviarCorreoAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "📧 [SIMULADOR CORREO -> {Destinatario}] Asunto: {Asunto} | Contenido: {Cuerpo}",
            destinatario,
            asunto,
            cuerpoHtml);

        return Task.CompletedTask;
    }

    public Task EnviarRecuperacionContrasenaAsync(string correoDestino, string nombreUsuario, string enlaceRestablecimiento, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
