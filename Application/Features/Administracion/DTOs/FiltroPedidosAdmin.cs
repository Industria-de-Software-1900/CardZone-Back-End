namespace Application.Features.Administracion.DTOs;

/// <summary>Filtros de GET /admin/pedidos. UsuarioId busca como comprador o vendedor.</summary>
public class FiltroPedidosAdmin : FiltroPaginadoAdmin
{
    public string? Estado { get; init; }
    public Guid? UsuarioId { get; init; }
}
