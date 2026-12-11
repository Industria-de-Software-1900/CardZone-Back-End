namespace Application.Features.Administracion.DTOs;

/// <summary>Una fila de configuracion_precio, para armar el historial.</summary>
public record RegistroPrecio(
    string Clave,
    decimal Monto,
    string Moneda,
    DateTimeOffset VigenteDesde,
    Guid? CreadoPor);
