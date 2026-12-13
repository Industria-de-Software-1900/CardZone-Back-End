using Application.Features.Ofertas.DTOs;

namespace Application.Features.Ofertas.Interfaces;

public interface IContraofertarOferta
{
    Task<OfertaDto> EjecutarAsync(Guid ofertaId, ContraofertarRequest request, CancellationToken cancellationToken = default);
}
