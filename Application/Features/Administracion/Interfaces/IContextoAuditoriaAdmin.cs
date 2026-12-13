using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

/// <summary>
/// HU-15.1: la auditoría la escribe el filtro de [Auditar] al terminar la acción. Un caso de uso puede
/// detallar aquí qué cambió (estado antes y después) para que la fila sea más útil que el request.
/// </summary>
public interface IContextoAuditoriaAdmin
{
    DetalleAuditoria? Detalle { get; }

    void Detallar(string entidadId, object? antes, object? despues);
}
