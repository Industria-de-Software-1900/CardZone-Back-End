using Core.Entities;

namespace Application.Features.Pagos.Interfaces;

/// <summary>Carga el pedido con seguimiento y exige que quien opera tenga el rol indicado.</summary>
public interface IObtenedorPedidoParaPago
{
    /// <exception cref="Core.Exceptions.NotFoundException">El pedido no existe.</exception>
    /// <exception cref="Core.Exceptions.ForbiddenException">El usuario no es el comprador.</exception>
    Task<Pedido> ObtenerComoCompradorAsync(Guid pedidoId, CancellationToken cancellationToken = default);

    /// <exception cref="Core.Exceptions.NotFoundException">El pedido no existe.</exception>
    /// <exception cref="Core.Exceptions.ForbiddenException">El usuario no es el vendedor.</exception>
    Task<Pedido> ObtenerComoVendedorAsync(Guid pedidoId, CancellationToken cancellationToken = default);
}
