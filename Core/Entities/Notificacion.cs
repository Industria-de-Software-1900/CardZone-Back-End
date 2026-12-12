namespace Core.Entities;

/// <summary>Tabla notificacion: aviso dentro de la app para un usuario.</summary>
public class Notificacion
{
    private Notificacion() { }

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public string Titulo { get; private set; } = string.Empty;
    public string Texto { get; private set; } = string.Empty;
    public string? Enlace { get; private set; }
    public DateTimeOffset CreadaEn { get; private set; }
    public DateTimeOffset? LeidaEn { get; private set; }

    public static Notificacion Crear(
        Guid usuarioId,
        string tipo,
        string titulo,
        string texto,
        string? enlace,
        DateTimeOffset ahora) => new()
    {
        Id = Guid.NewGuid(),
        UsuarioId = usuarioId,
        Tipo = tipo,
        Titulo = titulo,
        Texto = texto,
        Enlace = enlace,
        CreadaEn = ahora
    };
}
