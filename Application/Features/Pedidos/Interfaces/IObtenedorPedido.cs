using Core.Entities;

namespace Application.Features.Pedidos.Interfaces;

/// <summary>Carga el pedido con seguimiento y exige que el usuario actual participe con el rol pedido.</summary>
public interface IObtenedorPedido
{
    /// <exception cref="Core.Exceptions.NotFoundException">El pedido no existe.</exception>
    /// <exception cref="Core.Exceptions.ForbiddenException">El usuario no es el vendedor.</exception>
    Task<(Pedido Pedido, Guid UsuarioId)> ObtenerComoVendedorAsync(Guid pedidoId, CancellationToken cancellationToken = default);

    /// <exception cref="Core.Exceptions.ForbiddenException">El usuario no es el comprador.</exception>
    Task<(Pedido Pedido, Guid UsuarioId)> ObtenerComoCompradorAsync(Guid pedidoId, CancellationToken cancellationToken = default);

    /// <exception cref="Core.Exceptions.ForbiddenException">El usuario no es comprador ni vendedor.</exception>
    Task<(Pedido Pedido, Guid UsuarioId)> ObtenerComoParticipanteAsync(Guid pedidoId, CancellationToken cancellationToken = default);
}
