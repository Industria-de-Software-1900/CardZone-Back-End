using Core.Entities;

namespace Application.Features.Pedidos.Interfaces;

public interface IPedidoWriteRepository
{
    /// <summary>
    /// Publicación con seguimiento y bloqueada hasta el fin de la transacción (SELECT ... FOR UPDATE):
    /// dos compras simultáneas se ejecutan una tras otra. Null si no existe. Requiere transacción abierta.
    /// </summary>
    Task<Publicacion?> BloquearPublicacionAsync(Guid publicacionId, CancellationToken cancellationToken = default);

    /// <summary>Pedido con seguimiento; null si no existe.</summary>
    Task<Pedido?> ObtenerPedidoAsync(Guid pedidoId, CancellationToken cancellationToken = default);

    /// <summary>Publicación con seguimiento (sin bloqueo); null si no existe.</summary>
    Task<Publicacion?> ObtenerPublicacionAsync(Guid publicacionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// HU-05.2: pedidos Enviado o EnPuntoEntrega que llegaron a ese estado antes del límite (según el historial),
    /// con seguimiento, los más antiguos primero.
    /// </summary>
    Task<IReadOnlyList<Pedido>> ListarEnEntregaDesdeAntesDeAsync(
        DateTimeOffset limite, int maximo, CancellationToken cancellationToken = default);

    void Agregar(Pedido pedido);

    void AgregarHistorial(HistorialEstadoPedido historial);
}
