namespace Application.Features.Administracion.DTOs;

/// <summary>Lo que un caso de uso aporta a la fila de auditoría de la solicitud actual.</summary>
public record DetalleAuditoria(string? EntidadId, object? Antes, object? Despues);
