using Application.Features.Pagos.DTOs;

namespace Application.Features.Pagos.Interfaces;

public interface IRechazarPago
{
    Task<PagoPedidoResponse> EjecutarAsync(
        Guid pedidoId,
        RechazarPagoRequest request,
        CancellationToken cancellationToken = default);
}
