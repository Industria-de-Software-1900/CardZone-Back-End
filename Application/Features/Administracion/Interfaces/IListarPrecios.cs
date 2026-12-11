using CardZone.Contracts.Administracion;

namespace Application.Features.Administracion.Interfaces;

public interface IListarPrecios
{
    Task<PreciosResponse> EjecutarAsync(CancellationToken cancellationToken = default);
}
