using Application.Features.Pedidos.DTOs;

namespace Application.Features.Pedidos.Interfaces;

/// <summary>HU-05.2: Vendedor: Pagado → Enviado (encomienda) o EnPuntoEntrega (en persona).</summary>
public interface IEnviarPedido
{
    Task<EstadoPedidoResponse> EjecutarAsync(Guid pedidoId, EnviarPedidoRequest request, CancellationToken cancellationToken = default);
}
