using Application.Features.Ofertas.DTOs;

namespace Application.Features.Ofertas.Interfaces;

public interface ICrearOferta
{
    Task<OfertaDto> EjecutarAsync(CrearOfertaRequest request, CancellationToken cancellationToken = default);
}
