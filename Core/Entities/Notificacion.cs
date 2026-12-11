namespace Core.Entities;

/// <summary>
/// Aviso dentro de la app para un usuario (tabla notificacion, HU-14.1).
/// </summary>
public class Notificacion : BaseEntity
{
    public const int LongitudMaximaTitulo = 120;
    public const int LongitudMaximaTexto = 300;
    public const int LongitudMaximaEnlace = 200;

    public Guid UsuarioId { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public string Titulo { get; private set; } = string.Empty;
    public string Texto { get; private set; } = string.Empty;
    public string? Enlace { get; private set; }
    public DateTimeOffset CreadaEn { get; private set; }
    public DateTimeOffset? LeidaEn { get; private set; }

    private Notificacion() { }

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
        Titulo = Recortar(titulo, LongitudMaximaTitulo),
        Texto = Recortar(texto, LongitudMaximaTexto),
        Enlace = enlace is null ? null : Recortar(enlace, LongitudMaximaEnlace),
        CreadaEn = ahora
    };

    private static string Recortar(string valor, int maximo)
    {
        var limpio = valor.Trim();
        return limpio.Length <= maximo ? limpio : limpio[..(maximo - 1)] + "…";
    }
}
