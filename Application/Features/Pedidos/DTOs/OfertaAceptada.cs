namespace Application.Features.Pedidos.DTOs;

/// <summary>HU-07.2: el pedido se crea al precio de la oferta aceptada, no al publicado.</summary>
public record OfertaAceptada(Guid OfertaId, decimal Precio);
