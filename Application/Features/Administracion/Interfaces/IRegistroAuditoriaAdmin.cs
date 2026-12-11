namespace Application.Features.Administracion.Interfaces;

/// <summary>
/// HU-15.1: agrega una acción de administrador a la auditoría (admin e IP salen de la solicitud actual).
/// No guarda: se persiste en el mismo SaveChangesAsync que el cambio auditado.
/// </summary>
public interface IRegistroAuditoriaAdmin
{
    void Registrar(string accion, string entidad, string entidadId, object? antes, object? despues);
}
