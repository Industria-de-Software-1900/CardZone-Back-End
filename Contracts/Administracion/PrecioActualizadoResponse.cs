namespace CardZone.Contracts.Administracion;

/// <summary>HU-15.5: el precio creado. Programado indica que todavía no está vigente.</summary>
public record PrecioActualizadoResponse(
    string Clave,
    decimal Monto,
    string Moneda,
    DateTimeOffset VigenteDesde,
    bool Programado);
