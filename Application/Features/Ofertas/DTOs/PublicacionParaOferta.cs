namespace Application.Features.Ofertas.DTOs;

/// <summary>Lo que las ofertas necesitan de la publicación (lectura sin seguimiento).</summary>
public record PublicacionParaOferta(
    Guid Id,
    Guid VendedorId,
    string Titulo,
    string? FotoUrl,
    decimal? Precio,
    string Estado,
    string Modalidad,
    bool Eliminada,
    IReadOnlyList<string> MetodosPago,
    IReadOnlyList<string> TiposEntrega);
