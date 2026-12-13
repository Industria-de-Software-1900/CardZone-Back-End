using System.Text.Json;

namespace Application.Features.Administracion.DTOs;

/// <summary>Una fila de accion_admin; Antes y Despues son el JSON guardado tal cual.</summary>
public record AccionAdminDto(
    long Id,
    Guid AdminId,
    string Admin,
    string Accion,
    string Entidad,
    string EntidadId,
    JsonElement? Antes,
    JsonElement? Despues,
    string? Ip,
    DateTimeOffset Fecha);
