using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

public interface IPedidosAdminReadRepository
{
    /// <summary>Pedidos con comprador y vendedor, más recientes primero.</summary>
    Task<PaginadoResponse<PedidoAdminDto>> ListarAsync(FiltroPedidosAdmin filtro, CancellationToken cancellationToken = default);
}
