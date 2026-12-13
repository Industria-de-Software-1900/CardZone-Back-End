using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using FluentValidation;

namespace Application.Features.Administracion.Services;

/// <summary>HU-15.1: Pedidos con comprador y vendedor, más recientes primero.</summary>
public class ListarPedidosAdmin : IListarPedidosAdmin
{
    private readonly IValidator<FiltroPedidosAdmin> _validator;
    private readonly IPedidosAdminReadRepository _repository;

    public ListarPedidosAdmin(IValidator<FiltroPedidosAdmin> validator, IPedidosAdminReadRepository repository)
    {
        _validator = validator;
        _repository = repository;
    }

    public async Task<PaginadoResponse<PedidoAdminDto>> EjecutarAsync(
        FiltroPedidosAdmin filtro, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(filtro, cancellationToken);
        return await _repository.ListarAsync(filtro, cancellationToken);
    }
}
