namespace Core.Rules;

/// <summary>
/// HU-10.1: el motivo de un comprobante rechazado se guarda en historial_estado_pedido.nota
/// (la tabla transaccion no tiene columna para él). Formato: "Comprobante rechazado[: motivo]".
/// </summary>
public static class NotaRechazoPago
{
    public const string Prefijo = "Comprobante rechazado";
    private const string Separador = ": ";

    /// <summary>historial_estado_pedido.nota es varchar(300).</summary>
    public const int LongitudMaximaMotivo = 300 - 23; // 300 - (Prefijo + Separador)

    public static string Crear(string? motivo) =>
        string.IsNullOrWhiteSpace(motivo) ? Prefijo : $"{Prefijo}{Separador}{motivo.Trim()}";

    public static bool EsNotaDeRechazo(string? nota) =>
        nota is not null && nota.StartsWith(Prefijo, StringComparison.Ordinal);

    /// <summary>Motivo escrito por el vendedor, o null si no dio uno o la nota no es de rechazo.</summary>
    public static string? ExtraerMotivo(string? nota)
    {
        if (!EsNotaDeRechazo(nota) || nota!.Length <= Prefijo.Length + Separador.Length)
            return null;

        var motivo = nota[(Prefijo.Length + Separador.Length)..].Trim();
        return motivo.Length == 0 ? null : motivo;
    }
}
