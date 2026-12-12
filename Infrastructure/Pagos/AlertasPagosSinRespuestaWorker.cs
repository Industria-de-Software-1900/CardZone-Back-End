using Application.Features.Pagos.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Pagos;

/// <summary>
/// HU-10.1: tarea en segundo plano que alerta a moderación los comprobantes con más de 48 h sin respuesta.
/// Cada vuelta usa su propio scope (DbContext nuevo); un fallo se registra y se reintenta en la siguiente.
/// </summary>
public class AlertasPagosSinRespuestaWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<AlertasPagosOptions> _options;
    private readonly ILogger<AlertasPagosSinRespuestaWorker> _logger;

    public AlertasPagosSinRespuestaWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<AlertasPagosOptions> options,
        ILogger<AlertasPagosSinRespuestaWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var opciones = _options.Value;
        if (!opciones.Habilitado)
        {
            _logger.LogInformation("Alertas de pagos sin respuesta deshabilitadas.");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(opciones.IntervaloMinutos));
        do
        {
            await RevisarAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task RevisarAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var alertar = scope.ServiceProvider.GetRequiredService<IAlertarPagosSinRespuesta>();
            var alertados = await alertar.EjecutarAsync(cancellationToken);
            if (alertados > 0)
                _logger.LogWarning("{Cantidad} comprobante(s) sin respuesta del vendedor alertados a moderación.", alertados);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Apagado de la aplicación.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falló la revisión de comprobantes sin respuesta; se reintenta en la siguiente vuelta.");
        }
    }
}
