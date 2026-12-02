using System;
using Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Notifications;

public class SimuladorServicioSms : IServicioSms
{
    private readonly ILogger<SimuladorServicioSms> _logger;

    public SimuladorServicioSms(ILogger<SimuladorServicioSms> logger)
    {
        _logger = logger;
    }

    public Task EnviarSmsAsync(string numeroTelefono, string mensaje, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            " [SIMULADOR SMS -> {Telefono}] {Mensaje}",
            numeroTelefono,
            mensaje);
        return Task.CompletedTask;
    }
}
