namespace Application.Features.Pedidos.DTOs;

/// <summary>Cuerpo opcional de POST /pedidos/{id}/cancelar.</summary>
public record CancelarPedidoRequest(string? Motivo);
