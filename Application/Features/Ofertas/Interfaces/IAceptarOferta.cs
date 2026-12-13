using Application.Features.Ofertas.DTOs;

namespace Application.Features.Ofertas.Interfaces;

public interface IAceptarOferta
{
    Task<OfertaDto> EjecutarAsync(Guid ofertaId, CancellationToken cancellationToken = default);
}
