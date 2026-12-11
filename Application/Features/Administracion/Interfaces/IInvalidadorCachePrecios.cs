namespace Application.Features.Administracion.Interfaces;

/// <summary>HU-15.5: limpia el precio cacheado de una clave para que los servicios lean el nuevo valor al instante.</summary>
public interface IInvalidadorCachePrecios
{
    void Invalidar(string clave);
}
