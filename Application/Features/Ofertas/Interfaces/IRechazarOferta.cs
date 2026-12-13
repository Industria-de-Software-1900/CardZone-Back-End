using Application.Features.Ofertas.DTOs;

namespace Application.Features.Ofertas.Interfaces;

/// <summary>HU-07.2: rechaza la oferta vigente.</summary>
public interface IRechazarOferta
{
    Task<OfertaDto> EjecutarAsync(Guid ofertaId, CancellationToken cancellationToken = default);
}
