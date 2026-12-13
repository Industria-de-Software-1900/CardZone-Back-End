namespace Core.Entities;

/// <summary>Tabla notificacion (HU-14.1): aviso dentro de la app para un usuario.</summary>
public class Notificacion
{
    public const int LongitudMaximaTitulo = 120;
    public const int LongitudMaximaTexto = 300;
    public const int LongitudMaximaEnlace = 200;

    private Notificacion() { }

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public string Titulo { get; private set; } = string.Empty;
    public string Texto { get; private set; } = string.Empty;
    public string? Enlace { get; private set; }
    public DateTimeOffset CreadaEn { get; private set; }
    public DateTimeOffset? LeidaEn { get; private set; }

    public bool EstaLeida => LeidaEn is not null;

    /// <summary>Título y texto se recortan a lo que admite la tabla (los textos libres, como un motivo, pueden ser largos).</summary>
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
        Enlace = enlace is { Length: > LongitudMaximaEnlace } ? null : enlace,
        CreadaEn = ahora
    };

    /// <summary>Idempotente: una notificación ya leída conserva su fecha de lectura.</summary>
    public void MarcarLeida(DateTimeOffset ahora)
    {
        LeidaEn ??= ahora;
    }

    private static string Recortar(string valor, int maximo) =>
        valor.Length <= maximo ? valor : string.Concat(valor.AsSpan(0, maximo - 1), "…");
}
