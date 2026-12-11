namespace Core.Events;

/// <summary>
/// Se lanza cuando una publicación nueva queda guardada (HU-03.4).
/// Lleva los datos que necesitan los manejadores para no volver a consultar la base.
/// </summary>
public record PublicacionCreada(
    Guid PublicacionId,
    Guid VendedorId,
    string Titulo,
    string? Descripcion,
    decimal? Precio,
    short CategoriaId,
    string Ciudad,
    DateTimeOffset OcurridoEn) : IEventoDominio;
