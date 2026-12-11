using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Caching;

/// <summary>
/// Decorator de HU-15.5: guarda el precio vigente de cada clave 10 minutos. Si hay un precio programado que entra
/// antes, la entrada vence en ese momento para no servir el valor viejo. Al guardar un precio se limpia con
/// <see cref="InvalidadorCachePrecios"/>.
/// </summary>
public class ProveedorPreciosCacheado : IProveedorPrecios
{
    public static readonly TimeSpan Duracion = TimeSpan.FromMinutes(10);

    private readonly IProveedorPrecios _inner;
    private readonly IMemoryCache _cache;
    private readonly TimeProvider _timeProvider;

    public ProveedorPreciosCacheado(IProveedorPrecios inner, IMemoryCache cache, TimeProvider timeProvider)
    {
        _inner = inner;
        _cache = cache;
        _timeProvider = timeProvider;
    }

    public static string ClaveCache(string clave) => $"precios:{clave}";

    /// <summary>10 minutos, o menos si el próximo precio programado empieza antes.</summary>
    public static TimeSpan CalcularDuracion(DateTimeOffset ahora, DateTimeOffset? proximoCambio)
    {
        if (proximoCambio is null)
            return Duracion;

        var hastaCambio = proximoCambio.Value - ahora;
        return hastaCambio < Duracion ? hastaCambio : Duracion;
    }

    public async Task<PrecioVigente> ObtenerPrecioVigenteAsync(string clave, CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(ClaveCache(clave), out PrecioVigente? enCache) && enCache is not null)
            return enCache;

        var precio = await _inner.ObtenerPrecioVigenteAsync(clave, cancellationToken);

        var duracion = CalcularDuracion(_timeProvider.GetUtcNow(), precio.ProximoCambio);
        if (duracion > TimeSpan.Zero)
            _cache.Set(ClaveCache(clave), precio, duracion);

        return precio;
    }
}
