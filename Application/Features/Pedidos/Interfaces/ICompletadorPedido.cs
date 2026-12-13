using Core.Entities;

namespace Application.Features.Pedidos.Interfaces;

/// <summary>
/// HU-05.2: cierre común de un pedido (manual o automático): Recibido → Completado, publicación Vendida y
/// ventas completadas del vendedor al día. Abre su propia transacción (o se une a una abierta).
/// </summary>
public interface ICompletadorPedido
{
    Task CompletarAsync(Pedido pedido, Guid? usuarioId, CancellationToken cancellationToken = default);
}
