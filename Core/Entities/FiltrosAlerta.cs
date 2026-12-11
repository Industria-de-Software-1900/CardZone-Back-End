namespace Core.Entities;

/// <summary>
/// Filtros opcionales de una alerta, guardados en alerta_busqueda.filtros (jsonb).
/// </summary>
public record FiltrosAlerta(short? CategoriaId = null, string? Ciudad = null)
{
    public static FiltrosAlerta Vacios { get; } = new();
}
