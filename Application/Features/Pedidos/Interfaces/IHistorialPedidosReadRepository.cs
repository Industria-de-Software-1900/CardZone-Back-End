using Application.Common.DTOs;
using Application.Features.Pedidos.DTOs;

namespace Application.Features.Pedidos.Interfaces;

public interface IHistorialPedidosReadRepository
{
    /// <summary>
    /// HU-05.3: pedidos donde el usuario es comprador (o vendedor), del más reciente al más antiguo
    /// (usa ix_pedido_comprador / ix_pedido_vendedor).
    /// </summary>
    Task<PaginadoResponse<PedidoResumenDto>> ListarAsync(
        Guid usuarioId, bool comoVendedor, string? estado, int pagina, int tamanoPagina,
        CancellationToken cancellationToken = default);
}
