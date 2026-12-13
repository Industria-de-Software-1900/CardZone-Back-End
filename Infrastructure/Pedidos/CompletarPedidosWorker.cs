using Application.Features.Pedidos.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Pedidos;

/// <summary>
/// HU-05.2: tarea en segundo plano que completa los pedidos enviados hace 7 días o más sin confirmación del
/// comprador. Cada vuelta usa su propio scope (DbContext nuevo); un fallo se registra y se reintenta en la siguiente.
/// </summary>
public class CompletarPedidosWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<CompletarPedidosOptions> _options;
    private readonly ILogger<CompletarPedidosWorker> _logger;

    public CompletarPedidosWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<CompletarPedidosOptions> options,
        ILogger<CompletarPedidosWorker> logger)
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
            _logger.LogInformation("Cierre automático de pedidos deshabilitado.");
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
            var completar = scope.ServiceProvider.GetRequiredService<ICompletarPedidosSinConfirmar>();
            var completados = await completar.EjecutarAsync(cancellationToken);
            if (completados > 0)
                _logger.LogInformation("{Cantidad} pedido(s) completados automáticamente tras 7 días sin confirmación.", completados);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Apagado de la aplicación.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falló el cierre automático de pedidos; se reintenta en la siguiente vuelta.");
        }
    }
}
