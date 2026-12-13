namespace Application.Features.Pedidos.DTOs;

/// <summary>Cuerpo de POST /api/v1/pedidos. PuntoEncuentro solo con entrega EnPersona.</summary>
public record CrearPedidoRequest(Guid PublicacionId, string MetodoPago, string TipoEntrega, string? PuntoEncuentro);
