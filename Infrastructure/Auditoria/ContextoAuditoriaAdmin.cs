using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;

namespace Infrastructure.Auditoria;

/// <summary>HU-15.1: detalle de auditoría de la solicitud actual (scoped).</summary>
public class ContextoAuditoriaAdmin : IContextoAuditoriaAdmin
{
    public DetalleAuditoria? Detalle { get; private set; }

    public void Detallar(string entidadId, object? antes, object? despues) =>
        Detalle = new DetalleAuditoria(entidadId, antes, despues);
}
