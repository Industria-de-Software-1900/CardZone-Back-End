using Core.Entities;

namespace Application.Features.Pagos.Interfaces;

public interface IPagoWriteRepository
{
    /// <summary>Pedido con seguimiento; null si no existe.</summary>
    Task<Pedido?> ObtenerPedidoAsync(Guid pedidoId, CancellationToken cancellationToken = default);

    /// <summary>Último pago (concepto Pedido) del pedido, con seguimiento; null si no tiene.</summary>
    Task<Transaccion?> ObtenerUltimoPagoAsync(Guid pedidoId, CancellationToken cancellationToken = default);

    void AgregarTransaccion(Transaccion transaccion);

    void AgregarHistorial(HistorialEstadoPedido historial);
}
