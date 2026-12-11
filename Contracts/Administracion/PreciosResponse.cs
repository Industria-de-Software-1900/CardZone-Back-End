namespace CardZone.Contracts.Administracion;

/// <summary>HU-15.5: precios configurables con su valor vigente e historial, por clave.</summary>
public record PreciosResponse(IReadOnlyList<PrecioClaveDto> Precios);

/// <summary>Vigente es null si la clave solo tiene precios programados a futuro.</summary>
public record PrecioClaveDto(
    string Clave,
    string Moneda,
    PrecioRegistroDto? Vigente,
    IReadOnlyList<PrecioRegistroDto> Historial);

/// <summary>Estado: Programado (futuro), Vigente o Anterior.</summary>
public record PrecioRegistroDto(
    decimal Monto,
    DateTimeOffset VigenteDesde,
    Guid? CreadoPor,
    string Estado);

public static class EstadosPrecio
{
    public const string Programado = "Programado";
    public const string Vigente = "Vigente";
    public const string Anterior = "Anterior";
}
