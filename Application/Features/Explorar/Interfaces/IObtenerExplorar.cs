using CardZone.Contracts.Explorar;

namespace Application.Features.Explorar.Interfaces;

public interface IObtenerExplorar
{
    Task<ExplorarResponse> EjecutarAsync(CancellationToken cancellationToken = default);
}
