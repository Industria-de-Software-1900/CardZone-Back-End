using System.Net;

namespace Core.Entities;

/// <summary>HU-15.1: registro de auditoría de una acción de administrador (tabla de solo inserción).</summary>
public class AccionAdmin
{
    // Constructor privado requerido por EF Core
    private AccionAdmin() { }

    public AccionAdmin(
        Guid adminId,
        string accion,
        string entidad,
        string entidadId,
        string? antes,
        string? despues,
        IPAddress? ip,
        DateTimeOffset fecha)
    {
        AdminId = adminId;
        Accion = accion;
        Entidad = entidad;
        EntidadId = entidadId;
        Antes = antes;
        Despues = despues;
        Ip = ip;
        Fecha = fecha;
    }

    public long Id { get; private set; }
    public Guid AdminId { get; private set; }
    public string Accion { get; private set; } = string.Empty;
    public string Entidad { get; private set; } = string.Empty;
    public string EntidadId { get; private set; } = string.Empty;
    /// <summary>jsonb con el estado anterior.</summary>
    public string? Antes { get; private set; }
    /// <summary>jsonb con el estado nuevo.</summary>
    public string? Despues { get; private set; }
    public IPAddress? Ip { get; private set; }
    public DateTimeOffset Fecha { get; private set; }
}
