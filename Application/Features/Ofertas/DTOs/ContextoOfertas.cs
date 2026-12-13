using Core.Entities;

namespace Application.Features.Ofertas.DTOs;

/// <summary>Lo necesario para armar los OfertaDto de una conversación (lectura, sin seguimiento).</summary>
public record ContextoOfertas(
    Guid ConversacionId,
    Guid PublicacionId,
    Guid CompradorId,
    Guid VendedorId,
    string Titulo,
    string? FotoUrl,
    decimal? Precio,
    IReadOnlyList<Oferta> Filas,
    IReadOnlyDictionary<Guid, Guid> PedidoPorOferta);
