namespace Application.Features.Administracion.DTOs;

/// <summary>Nuevo valor de un precio. Sin VigenteDesde aplica desde ya; con fecha futura queda programado.</summary>
public record ActualizarPrecioRequest(decimal Monto, DateTimeOffset? VigenteDesde);
