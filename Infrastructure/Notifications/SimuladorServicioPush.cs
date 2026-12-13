using Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Notifications;

/// <summary>Push de desarrollo: no sale a ninguna parte, solo deja el envío en el log (como el simulador de SMS).</summary>
public class SimuladorServicioPush : IServicioPush
{
    private readonly ILogger<SimuladorServicioPush> _logger;

    public SimuladorServicioPush(ILogger<SimuladorServicioPush> logger)
    {
        _logger = logger;
    }

    public Task<ResultadoPush> EnviarAsync(
        MensajePush mensaje,
        IReadOnlyCollection<string> tokens,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[SIMULADOR PUSH -> {Dispositivos} dispositivo(s)] {Titulo} | {Texto} | Datos: {Datos}",
            tokens.Count,
            mensaje.Titulo,
            mensaje.Texto,
            string.Join(", ", mensaje.Datos.Select(d => $"{d.Key}={d.Value}")));

        return Task.FromResult(new ResultadoPush(tokens.Count, []));
    }
}
