using Application.Features.Ofertas.DTOs;

namespace Application.Features.Ofertas.Interfaces;

/// <summary>HU-07.2: crea una oferta hija con otro monto y cierra la anterior.</summary>
public interface IContraofertar
{
    Task<OfertaDto> EjecutarAsync(Guid ofertaId, MontoOfertaRequest request, CancellationToken cancellationToken = default);
}
