using Application.Features.Ofertas.DTOs;
using Application.Features.Pedidos.DTOs;

namespace Application.Features.Ofertas.Interfaces;

public interface IPagarOferta
{
    Task<PedidoCreadoResponse> EjecutarAsync(Guid ofertaId, PagarOfertaRequest request, CancellationToken cancellationToken = default);
}
