namespace Core.Constants;

/// <summary>Valores del CHECK ck_publicacion_tipo_entrega.</summary>
public static class TiposEntregaPublicacion
{
    public const string EnPersona = "EnPersona";
    public const string Encomienda = "Encomienda";

    public static readonly IReadOnlyList<string> Todos = [EnPersona, Encomienda];
}
