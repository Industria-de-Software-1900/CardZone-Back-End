namespace Core.Constants;

/// <summary>Idiomas admitidos para detalle_tcg.idioma.</summary>
public static class IdiomasCarta
{
    public const string Espanol = "Español";
    public const string Ingles = "Inglés";
    public const string Japones = "Japonés";

    public static readonly IReadOnlyList<string> Todos = [Espanol, Ingles, Japones];
}
