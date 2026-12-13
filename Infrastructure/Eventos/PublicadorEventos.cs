using Application.Common.Interfaces;
using Core.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Eventos;

/// <summary>
/// Publica en proceso y en el mismo scope de la solicitud: resuelve los IManejadorEvento del evento y los
/// ejecuta en orden. El evento ya ocurrió (se publica tras guardar), así que un manejador que falla solo
/// se registra; los demás se ejecutan igual y la operación original responde con éxito.
/// </summary>
public class PublicadorEventos : IPublicadorEventos
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<PublicadorEventos> _logger;

    public PublicadorEventos(IServiceProvider serviceProvider, ILogger<PublicadorEventos> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task PublicarAsync<TEvento>(TEvento evento, CancellationToken cancellationToken = default)
        where TEvento : IEventoDominio
    {
        foreach (var manejador in _serviceProvider.GetServices<IManejadorEvento<TEvento>>())
        {
            try
            {
                await manejador.ManejarAsync(evento, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Falló {Manejador} al manejar {Evento}.",
                    manejador.GetType().Name, typeof(TEvento).Name);
            }
        }
    }
}
