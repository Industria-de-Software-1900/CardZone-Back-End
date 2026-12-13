using Application.Features.Ofertas.DTOs;

namespace Application.Features.Ofertas.Interfaces;

public interface IListarOfertasConversacion
{
    Task<IReadOnlyList<OfertaDto>> EjecutarAsync(Guid conversacionId, CancellationToken cancellationToken = default);
}
