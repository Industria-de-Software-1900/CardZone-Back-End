namespace Core.Entities;

/// <summary>
/// Tabla preferencia_notificacion (HU-14.1). Sin fila para (tipo, canal), el canal está activo.
/// </summary>
public class PreferenciaNotificacion
{
    private PreferenciaNotificacion() { }

    public Guid UsuarioId { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public string Canal { get; private set; } = string.Empty;
    public bool Activa { get; private set; }

    public static PreferenciaNotificacion Crear(Guid usuarioId, string tipo, string canal, bool activa) => new()
    {
        UsuarioId = usuarioId,
        Tipo = tipo,
        Canal = canal,
        Activa = activa
    };

    public void CambiarActiva(bool activa) => Activa = activa;
}
