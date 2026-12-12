using CardZone.Contracts.Vendedor;

namespace Application.Features.Vendedor.Interfaces;

public interface IObtenerResumenVendedor
{
    Task<ResumenVendedorResponse> EjecutarAsync(CancellationToken cancellationToken = default);
}
