using Application.Features.Pedidos.DTOs;

namespace Application.Features.Pedidos.Interfaces;

/// <summary>HU-05.2: Completa los pedidos enviados hace 7 días o más sin confirmación. Devuelve cuántos.</summary>
public interface ICompletarPedidosSinConfirmar
{
    Task<int> EjecutarAsync(CancellationToken cancellationToken = default);
}
