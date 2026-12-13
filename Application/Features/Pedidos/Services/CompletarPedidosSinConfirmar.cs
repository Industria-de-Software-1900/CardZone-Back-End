using Application.Features.Pedidos.Interfaces;
using Core.Rules;
using Microsoft.Extensions.Logging;

namespace Application.Features.Pedidos.Services;

/// <summary>
/// HU-05.2: completa solos los pedidos enviados (o en punto de entrega) hace 7 días o más que el comprador no
/// confirmó. Cada pedido se cierra por separado: si uno falla, los demás siguen.
/// </summary>
public class CompletarPedidosSinConfirmar : ICompletarPedidosSinConfirmar
{
    public const int MaximoPorVuelta = 200;

    private readonly IPedidoWriteRepository _repository;
    private readonly ICompletadorPedido _completador;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CompletarPedidosSinConfirmar> _logger;

    public CompletarPedidosSinConfirmar(
        IPedidoWriteRepository repository,
        ICompletadorPedido completador,
        TimeProvider timeProvider,
        ILogger<CompletarPedidosSinConfirmar> logger)
    {
        _repository = repository;
        _completador = completador;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<int> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var limite = PlazoConfirmacionRecibido.EnviadosAntesDe(_timeProvider.GetUtcNow());
        var pedidos = await _repository.ListarEnEntregaDesdeAntesDeAsync(limite, MaximoPorVuelta, cancellationToken);

        var completados = 0;
        foreach (var pedido in pedidos)
        {
            try
            {
                await _completador.CompletarAsync(pedido, usuarioId: null, cancellationToken);
                completados++;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo completar automáticamente el pedido {PedidoId}.", pedido.Id);
            }
        }

        return completados;
    }
}
