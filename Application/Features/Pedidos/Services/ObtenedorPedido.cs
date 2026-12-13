using Application.Common.Interfaces;
using Application.Features.Pedidos.Interfaces;
using Core.Entities;
using Core.Exceptions;

namespace Application.Features.Pedidos.Services;

public class ObtenedorPedido : IObtenedorPedido
{
    private readonly IPedidoWriteRepository _repository;
    private readonly ICurrentUserService _currentUser;

    public ObtenedorPedido(IPedidoWriteRepository repository, ICurrentUserService currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public Task<(Pedido Pedido, Guid UsuarioId)> ObtenerComoVendedorAsync(Guid pedidoId, CancellationToken cancellationToken = default) =>
        ObtenerAsync(pedidoId, (p, u) => p.EsVendedor(u), "Solo el vendedor puede hacer esto con el pedido.", cancellationToken);

    public Task<(Pedido Pedido, Guid UsuarioId)> ObtenerComoCompradorAsync(Guid pedidoId, CancellationToken cancellationToken = default) =>
        ObtenerAsync(pedidoId, (p, u) => p.EsComprador(u), "Solo el comprador puede hacer esto con el pedido.", cancellationToken);

    public Task<(Pedido Pedido, Guid UsuarioId)> ObtenerComoParticipanteAsync(Guid pedidoId, CancellationToken cancellationToken = default) =>
        ObtenerAsync(pedidoId, (p, u) => p.EsComprador(u) || p.EsVendedor(u), "No participas en este pedido.", cancellationToken);

    private async Task<(Pedido, Guid)> ObtenerAsync(
        Guid pedidoId, Func<Pedido, Guid, bool> permitido, string mensaje, CancellationToken cancellationToken)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var pedido = await _repository.ObtenerPedidoAsync(pedidoId, cancellationToken)
            ?? throw new NotFoundException("El pedido no existe.");

        if (!permitido(pedido, usuarioId))
            throw new ForbiddenException(mensaje);

        return (pedido, usuarioId);
    }
}
