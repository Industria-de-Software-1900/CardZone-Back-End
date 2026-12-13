namespace Core.Events;

/// <summary>HU-04.2: el verificador registró el reporte de una publicación.</summary>
public record VerificacionResuelta(
    Guid PublicacionId,
    Guid VendedorId,
    string Titulo,
    bool Autentico,
    string? Motivo,
    DateTimeOffset OcurridoEn) : IEventoDominio;
