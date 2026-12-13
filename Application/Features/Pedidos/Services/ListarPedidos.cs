using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using FluentValidation;

namespace Application.Features.Pedidos.Services;

/// <summary>HU-05.3: compras o ventas del usuario actual; nunca pedidos donde no participa.</summary>
public class ListarPedidos : IListarPedidos
{
    private readonly IValidator<ListarPedidosQuery> _validator;
    private readonly IHistorialPedidosReadRepository _repository;
    private readonly ICurrentUserService _currentUser;

    public ListarPedidos(
        IValidator<ListarPedidosQuery> validator,
        IHistorialPedidosReadRepository repository,
        ICurrentUserService currentUser)
    {
        _validator = validator;
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<PaginadoResponse<PedidoResumenDto>> EjecutarAsync(
        ListarPedidosQuery query, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        return await _repository.ListarAsync(
            usuarioId, RolPedido.EsVendedor(query.Rol), query.Estado, query.Pagina, query.TamanoPagina, cancellationToken);
    }
}
