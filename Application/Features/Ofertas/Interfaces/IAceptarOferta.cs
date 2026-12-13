using Application.Features.Ofertas.DTOs;

namespace Application.Features.Ofertas.Interfaces;

/// <summary>HU-07.2: acepta el último monto y crea el pedido a ese precio. Idempotente.</summary>
public interface IAceptarOferta
{
    Task<OfertaDto> EjecutarAsync(Guid ofertaId, CancellationToken cancellationToken = default);
}
