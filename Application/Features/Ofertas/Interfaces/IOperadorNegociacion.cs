using Application.Features.Ofertas.DTOs;
using Core.Entities;
using Core.Rules;

namespace Application.Features.Ofertas.Interfaces;

/// <summary>Pasos comunes de los casos de uso de ofertas: cargar, mapear y publicar en el chat.</summary>
public interface IOperadorNegociacion
{
    /// <summary>Negociaciones de la conversación. Con bloquear, la conversación queda bloqueada (requiere transacción).</summary>
    Task<IReadOnlyList<NegociacionOferta>> CargarAsync(
        Conversacion conversacion, decimal precioPublicado, bool bloquear, CancellationToken cancellationToken = default);

    /// <summary>La negociación que contiene la oferta, con su publicación.</summary>
    /// <exception cref="Core.Exceptions.NotFoundException">La oferta no existe.</exception>
    Task<(NegociacionOferta Negociacion, PublicacionParaOferta Publicacion)> CargarPorOfertaAsync(
        Guid ofertaId, bool bloquear, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OfertaDto>> ADtosAsync(
        IReadOnlyList<NegociacionOferta> negociaciones, PublicacionParaOferta publicacion, CancellationToken cancellationToken = default);

    /// <summary>Publica en el chat; si falla, lo registra y sigue (la oferta ya está guardada).</summary>
    Task PublicarEnChatAsync(Oferta oferta, Guid autorId, string texto, CancellationToken cancellationToken = default);
}
