using Application.Features.Vendedor.DTOs;

namespace Application.Features.Vendedor.Interfaces;

public interface IResumenVendedorReadRepository
{
    /// <summary>Las ventas se cuentan en [inicioMesUtc, finMesUtc); el resto de totales no depende del mes.</summary>
    Task<TotalesVendedor> ObtenerTotalesAsync(
        Guid vendedorId,
        DateTimeOffset inicioMesUtc,
        DateTimeOffset finMesUtc,
        CancellationToken cancellationToken = default);
}
