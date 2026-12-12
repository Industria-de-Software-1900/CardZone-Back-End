using Application.Features.Pagos.DTOs;

namespace Application.Features.Pagos.Interfaces;

public interface IConfirmarPago
{
    Task<PagoPedidoResponse> EjecutarAsync(Guid pedidoId, CancellationToken cancellationToken = default);
}
