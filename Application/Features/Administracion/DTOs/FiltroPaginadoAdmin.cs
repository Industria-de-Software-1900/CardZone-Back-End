namespace Application.Features.Administracion.DTOs;

/// <summary>HU-15.1: paginación y rango de fechas comunes a las consultas de administración.</summary>
public abstract class FiltroPaginadoAdmin
{
    public int Pagina { get; init; } = 1;
    public int TamanoPagina { get; init; } = 20;

    /// <summary>Desde esta fecha, inclusive.</summary>
    public DateTimeOffset? Desde { get; init; }

    /// <summary>Hasta esta fecha, exclusive.</summary>
    public DateTimeOffset? Hasta { get; init; }
}
