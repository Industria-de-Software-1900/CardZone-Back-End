namespace Application.Features.Ofertas.DTOs;

/// <summary>
/// Una negociación (contrato docs/api/contrato-ofertas.md del front). Id es la oferta vigente: tras una
/// contraoferta cambia. Estado: Pendiente (responde el vendedor), Contraofertada (responde el comprador),
/// Aceptada, Rechazada o Vencida.
/// </summary>
public record OfertaDto(
    Guid Id,
    Guid PublicacionId,
    Guid ConversacionId,
    Guid CompradorId,
    Guid VendedorId,
    decimal PrecioPublicado,
    decimal MontoActual,
    string Estado,
    IReadOnlyList<RondaOfertaDto> Rondas,
    DateTimeOffset? VenceEn,
    Guid? PedidoId,
    DateTimeOffset CreadaEn,
    PublicacionOfertaDto Publicacion);

public record RondaOfertaDto(Guid AutorId, decimal Monto, DateTimeOffset CreadaEn);

public record PublicacionOfertaDto(string Titulo, string? FotoUrl);
