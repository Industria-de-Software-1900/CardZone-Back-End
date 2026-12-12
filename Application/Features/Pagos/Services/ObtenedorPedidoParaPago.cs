using Application.Common.Interfaces;
using Application.Features.Pagos.Interfaces;
using Core.Entities;
using Core.Exceptions;

namespace Application.Features.Pagos.Services;

public class ObtenedorPedidoParaPago : IObtenedorPedidoParaPago
{
    private readonly IPagoWriteRepository _writeRepository;
    private readonly ICurrentUserService _currentUser;

    public ObtenedorPedidoParaPago(IPagoWriteRepository writeRepository, ICurrentUserService currentUser)
    {
        _writeRepository = writeRepository;
        _currentUser = currentUser;
    }

    public async Task<Pedido> ObtenerComoCompradorAsync(Guid pedidoId, CancellationToken cancellationToken = default)
    {
        var (pedido, usuarioId) = await ObtenerAsync(pedidoId, cancellationToken);
        if (!pedido.EsComprador(usuarioId))
            throw new ForbiddenException("Solo el comprador puede subir el comprobante de pago.");

        return pedido;
    }

    public async Task<Pedido> ObtenerComoVendedorAsync(Guid pedidoId, CancellationToken cancellationToken = default)
    {
        var (pedido, usuarioId) = await ObtenerAsync(pedidoId, cancellationToken);
        if (!pedido.EsVendedor(usuarioId))
            throw new ForbiddenException("Solo el vendedor puede confirmar o rechazar el pago.");

        return pedido;
    }

    private async Task<(Pedido Pedido, Guid UsuarioId)> ObtenerAsync(Guid pedidoId, CancellationToken cancellationToken)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var pedido = await _writeRepository.ObtenerPedidoAsync(pedidoId, cancellationToken)
            ?? throw new NotFoundException("El pedido no existe.");

        return (pedido, usuarioId);
    }
}
