using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

public interface IListarPedidosAdmin
{
    Task<PaginadoResponse<PedidoAdminDto>> EjecutarAsync(FiltroPedidosAdmin filtro, CancellationToken cancellationToken = default);
}
