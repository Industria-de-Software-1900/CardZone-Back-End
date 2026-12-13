namespace Core.Constants;

/// <summary>Valores del CHECK de reporte.motivo.</summary>
public static class MotivosReporte
{
    public const string Estafa = "Estafa";
    public const string ArticuloFalso = "ArticuloFalso";
    public const string PerfilFalso = "PerfilFalso";
    public const string Inapropiado = "Inapropiado";

    public static readonly IReadOnlyList<string> Todos = [Estafa, ArticuloFalso, PerfilFalso, Inapropiado];
}
