using Application.Features.Ofertas.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Ofertas;

/// <summary>
/// HU-07.2: tarea en segundo plano que marca Vencida las ofertas sin respuesta en 48 h. Cada vuelta usa su
/// propio scope; un fallo se registra y se reintenta en la siguiente.
/// </summary>
public class VencerOfertasWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<VencerOfertasOptions> _options;
    private readonly ILogger<VencerOfertasWorker> _logger;

    public VencerOfertasWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<VencerOfertasOptions> options,
        ILogger<VencerOfertasWorker> logger)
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
            _logger.LogInformation("Vencimiento automático de ofertas deshabilitado.");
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
            var vencer = scope.ServiceProvider.GetRequiredService<IVencerOfertas>();
            var vencidas = await vencer.EjecutarAsync(cancellationToken);
            if (vencidas > 0)
                _logger.LogInformation("{Cantidad} oferta(s) vencidas tras 48 horas sin respuesta.", vencidas);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Apagado de la aplicación.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falló el vencimiento de ofertas; se reintenta en la siguiente vuelta.");
        }
    }
}
