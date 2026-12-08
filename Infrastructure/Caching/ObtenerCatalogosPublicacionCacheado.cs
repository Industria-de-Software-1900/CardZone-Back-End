using Application.Features.Catalogos.DTOs;
using Application.Features.Catalogos.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Caching;

/// <summary>Decorator: guarda los catálogos del formulario de publicar en memoria durante una hora.</summary>
public class ObtenerCatalogosPublicacionCacheado : IObtenerCatalogosPublicacion
{
    public const string ClaveCache = "catalogos:publicacion";
    public static readonly TimeSpan Duracion = TimeSpan.FromHours(1);

    private readonly IObtenerCatalogosPublicacion _inner;
    private readonly IMemoryCache _cache;

    public ObtenerCatalogosPublicacionCacheado(IObtenerCatalogosPublicacion inner, IMemoryCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public async Task<CatalogosPublicacionResponse> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(ClaveCache, out CatalogosPublicacionResponse? enCache) && enCache is not null)
            return enCache;

        var catalogos = await _inner.EjecutarAsync(cancellationToken);
        _cache.Set(ClaveCache, catalogos, Duracion);
        return catalogos;
    }
}
