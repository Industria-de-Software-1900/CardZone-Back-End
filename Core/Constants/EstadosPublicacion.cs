namespace Core.Constants;

/// <summary>
/// Valores del CHECK de publicacion.estado.
/// </summary>
public static class EstadosPublicacion
{
    public const string Activa = "Activa";
    public const string Pausada = "Pausada";
    public const string EnNegociacion = "EnNegociacion";
    public const string Vendida = "Vendida";
    public const string Oculta = "Oculta";

    public static readonly IReadOnlyList<string> Todos = [Activa, Pausada, EnNegociacion, Vendida, Oculta];

    /// <summary>
    /// Estados que ocupan cupo del plan: la publicación sigue ofertada.
    /// </summary>
    public static readonly IReadOnlyList<string> CuentanParaLimite = [Activa, EnNegociacion];

    /// <summary>
    /// Estados que aparecen en la búsqueda pública (HU-03.2). Una publicación EnNegociacion ya tiene un
    /// pedido en curso y sale de la búsqueda (HU-05.1).
    /// </summary>
    public static readonly IReadOnlyList<string> Visibles = [Activa];
}
