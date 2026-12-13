using Core.Entities;

namespace Application.Features.Pedidos.Interfaces;

public interface IPedidoWriteRepository
{
    /// <summary>
    /// Publicación con seguimiento y bloqueada hasta el fin de la transacción (SELECT ... FOR UPDATE):
    /// dos compras simultáneas se ejecutan una tras otra. Null si no existe. Requiere transacción abierta.
    /// </summary>
    Task<Publicacion?> BloquearPublicacionAsync(Guid publicacionId, CancellationToken cancellationToken = default);

    void Agregar(Pedido pedido);

    void AgregarHistorial(HistorialEstadoPedido historial);
}
