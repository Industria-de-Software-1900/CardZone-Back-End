namespace Core.Events;

/// <summary>HU-03.4: una publicación quedó Activa (al crearla o reactivarla); dispara las alertas de búsqueda.</summary>
public record PublicacionActivada(Guid PublicacionId, Guid VendedorId, string Titulo, DateTimeOffset OcurridoEn)
    : IEventoDominio;
