namespace Core.Rules;

/// <summary>
/// HU-10.2: el mes de los reportes se cuenta en hora de Honduras (UTC-6 fijo, sin horario de verano).
/// </summary>
public static class MesHonduras
{
    public static readonly TimeSpan Desfase = TimeSpan.FromHours(-6);

    /// <summary>Inicio (incluido) y fin (excluido) en UTC del mes hondureño que contiene <paramref name="ahora"/>.</summary>
    public static (DateTimeOffset InicioUtc, DateTimeOffset FinUtc) RangoUtc(DateTimeOffset ahora)
    {
        var local = ahora.ToOffset(Desfase);
        var inicio = new DateTimeOffset(local.Year, local.Month, 1, 0, 0, 0, Desfase);
        return (inicio.ToUniversalTime(), inicio.AddMonths(1).ToUniversalTime());
    }

    /// <summary>Mes hondureño en formato "yyyy-MM".</summary>
    public static string Etiqueta(DateTimeOffset ahora) => ahora.ToOffset(Desfase).ToString("yyyy-MM");
}
