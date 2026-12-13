using Application.Common.DTOs;
using Application.Features.Pedidos.DTOs;

namespace Application.Features.Pedidos.Interfaces;

public interface IListarPedidos
{
    Task<PaginadoResponse<PedidoResumenDto>> EjecutarAsync(ListarPedidosQuery query, CancellationToken cancellationToken = default);
}
