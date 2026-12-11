using Application.Features.Administracion.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Caching;

/// <summary>HU-15.5: quita de la caché el precio de una clave al guardar un valor nuevo.</summary>
public class InvalidadorCachePrecios : IInvalidadorCachePrecios
{
    private readonly IMemoryCache _cache;

    public InvalidadorCachePrecios(IMemoryCache cache)
    {
        _cache = cache;
    }

    public void Invalidar(string clave) => _cache.Remove(ProveedorPreciosCacheado.ClaveCache(clave));
}
