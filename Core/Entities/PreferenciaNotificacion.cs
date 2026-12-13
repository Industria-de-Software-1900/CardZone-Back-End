namespace Core.Entities;

/// <summary>
/// Tabla preferencia_notificacion (clave: usuario + tipo + canal). Una fila con Activa = false apaga ese canal
/// para ese tipo; sin fila el canal está activo. HU-14.1 agrega la edición de preferencias.
/// </summary>
public class PreferenciaNotificacion
{
    // Constructor privado requerido por EF Core
    private PreferenciaNotificacion() { }

    public Guid UsuarioId { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public string Canal { get; private set; } = string.Empty;
    public bool Activa { get; private set; } = true;
}
