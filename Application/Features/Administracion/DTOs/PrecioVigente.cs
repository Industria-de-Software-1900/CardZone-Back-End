namespace Application.Features.Administracion.DTOs;

/// <summary>
/// Precio que aplica ahora para una clave. ProximoCambio es la fecha del siguiente precio programado,
/// si lo hay: sirve para no cachear el valor más allá de ese momento.
/// </summary>
public record PrecioVigente(
    string Clave,
    decimal Monto,
    string Moneda,
    DateTimeOffset VigenteDesde,
    DateTimeOffset? ProximoCambio);
