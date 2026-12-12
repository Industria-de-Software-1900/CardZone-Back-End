using Application.Features.Pagos.DTOs;

namespace Application.Features.Pagos.Interfaces;

public interface ISubirComprobante
{
    Task<PagoPedidoResponse> EjecutarAsync(SubirComprobanteRequest request, CancellationToken cancellationToken = default);
}
