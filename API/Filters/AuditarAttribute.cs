namespace CardZone.API.Filters;

/// <summary>
/// HU-15.1: la acción de administrador queda en accion_admin si termina bien. Lo aplica
/// <see cref="FiltroAccionesAuditadas"/> a POST, PUT, PATCH y DELETE.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class AuditarAttribute : Attribute
{
    public AuditarAttribute(string entidad, string accion)
    {
        Entidad = entidad;
        Accion = accion;
    }

    /// <summary>Tabla o recurso afectado (p. ej. transaccion).</summary>
    public string Entidad { get; }

    /// <summary>Nombre de la acción (p. ej. ConfirmarDestacado).</summary>
    public string Accion { get; }
}
