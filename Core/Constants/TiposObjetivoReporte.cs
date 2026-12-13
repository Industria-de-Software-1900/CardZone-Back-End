namespace Core.Constants;

/// <summary>Valores del CHECK de reporte.tipo_objetivo: qué se está reportando.</summary>
public static class TiposObjetivoReporte
{
    public const string Usuario = "Usuario";
    public const string Publicacion = "Publicacion";

    public static readonly IReadOnlyList<string> Todos = [Usuario, Publicacion];
}
