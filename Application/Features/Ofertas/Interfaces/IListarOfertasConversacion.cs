using Application.Features.Ofertas.DTOs;

namespace Application.Features.Ofertas.Interfaces;

/// <summary>HU-07.2: negociaciones de una conversación, la más reciente al final.</summary>
public interface IListarOfertasConversacion
{
    Task<IReadOnlyList<OfertaDto>> EjecutarAsync(Guid conversacionId, CancellationToken cancellationToken = default);
}
