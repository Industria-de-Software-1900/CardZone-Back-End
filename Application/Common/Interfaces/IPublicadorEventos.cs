using Core.Events;

namespace Application.Common.Interfaces;

/// <summary>
/// Publica un evento de dominio a sus manejadores. Se llama después de SaveChangesAsync: el hecho ya
/// ocurrió, así que un manejador que falla se registra y no revierte ni interrumpe la operación.
/// </summary>
public interface IPublicadorEventos
{
    Task PublicarAsync<TEvento>(TEvento evento, CancellationToken cancellationToken = default)
        where TEvento : IEventoDominio;
}

/// <summary>Reacciona a un evento de dominio. Se registra en DI; puede haber varios por evento.</summary>
public interface IManejadorEvento<in TEvento> where TEvento : IEventoDominio
{
    Task ManejarAsync(TEvento evento, CancellationToken cancellationToken = default);
}
