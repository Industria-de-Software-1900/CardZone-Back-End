using Application.Features.Ofertas.DTOs;

namespace Application.Features.Ofertas.Interfaces;

/// <summary>HU-07.2: el comprador hace una oferta por una publicación (abre o reutiliza la conversación).</summary>
public interface ICrearOferta
{
    Task<OfertaDto> EjecutarAsync(CrearOfertaRequest request, CancellationToken cancellationToken = default);

    /// <summary>El comprador oferta dentro de una conversación existente.</summary>
    Task<OfertaDto> EjecutarEnConversacionAsync(Guid conversacionId, MontoOfertaRequest request, CancellationToken cancellationToken = default);
}
