using Application.Features.Mensajes.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Caching;

/// <summary>Decorator: guarda las palabras de riesgo 10 minutos (se consultan en cada mensaje de texto).</summary>
public class PalabrasRiesgoProviderCacheado : IPalabrasRiesgoProvider
{
    public const string ClaveCache = "chat:palabras-riesgo";
    public static readonly TimeSpan Duracion = TimeSpan.FromMinutes(10);

    private readonly IPalabrasRiesgoProvider _inner;
    private readonly IMemoryCache _cache;

    public PalabrasRiesgoProviderCacheado(IPalabrasRiesgoProvider inner, IMemoryCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public async Task<IReadOnlyList<string>> ObtenerActivasAsync(CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(ClaveCache, out IReadOnlyList<string>? enCache) && enCache is not null)
            return enCache;

        var palabras = await _inner.ObtenerActivasAsync(cancellationToken);
        _cache.Set(ClaveCache, palabras, Duracion);
        return palabras;
    }
}
