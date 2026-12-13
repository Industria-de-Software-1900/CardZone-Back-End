namespace Application.Features.Ofertas.DTOs;

public record CrearOfertaRequest(Guid PublicacionId, decimal Monto);

public record ContraofertarRequest(decimal Monto);

/// <summary>Checkout del comprador al precio de la oferta aceptada (mismos campos que POST /pedidos).</summary>
public record PagarOfertaRequest(string MetodoPago, string TipoEntrega, string? PuntoEncuentro);

public record RondaOfertaDto(Guid AutorId, decimal Monto, DateTimeOffset CreadaEn);

public record PublicacionOfertaDto(string Titulo, string? FotoUrl);

/// <summary>
/// Contrato HU-07.2 del front. Id es la primera ronda; MontoActual y VenceEn salen de la última.
/// PrecioPublicado es el precio actual de la publicación (el esquema no guarda una copia).
/// </summary>
public record OfertaDto(
    Guid Id,
    Guid PublicacionId,
    Guid ConversacionId,
    Guid CompradorId,
    Guid VendedorId,
    decimal? PrecioPublicado,
    decimal MontoActual,
    string Estado,
    IReadOnlyList<RondaOfertaDto> Rondas,
    DateTimeOffset? VenceEn,
    Guid? PedidoId,
    DateTimeOffset CreadaEn,
    PublicacionOfertaDto Publicacion);
