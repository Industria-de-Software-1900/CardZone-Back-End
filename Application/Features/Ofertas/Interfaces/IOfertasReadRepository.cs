using Application.Features.Ofertas.DTOs;

namespace Application.Features.Ofertas.Interfaces;

public interface IOfertasReadRepository
{
    /// <summary>Conversación a la que pertenece una ronda; null si la oferta no existe.</summary>
    Task<Guid?> ObtenerConversacionDeOfertaAsync(Guid ofertaId, CancellationToken cancellationToken = default);

    /// <summary>Datos de la conversación, sus rondas y los pedidos creados desde ellas; null si no existe.</summary>
    Task<ContextoOfertas?> ObtenerContextoAsync(Guid conversacionId, CancellationToken cancellationToken = default);
}
