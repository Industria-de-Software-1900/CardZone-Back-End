using System.Globalization;
using System.Text;

namespace Core.Rules;

/// <summary>
/// HU-07.3: un mensaje es riesgoso si contiene alguna palabra del catálogo palabra_riesgo, sin distinguir
/// mayúsculas, acentos ni espacios repetidos ("Depósito  Directo" coincide con "deposito directo").
/// </summary>
public static class DetectorRiesgo
{
    public static bool ContieneRiesgo(string? texto, IEnumerable<string> palabrasNormalizadas)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        var normalizado = Normalizar(texto);
        return palabrasNormalizadas.Any(p => p.Length > 0 && normalizado.Contains(p, StringComparison.Ordinal));
    }

    /// <summary>Minúsculas, sin diacríticos y con un solo espacio entre palabras.</summary>
    public static string Normalizar(string texto)
    {
        var descompuesto = texto.Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(descompuesto.Length);
        var espacioPrevio = true;

        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;

            if (char.IsWhiteSpace(c))
            {
                if (!espacioPrevio)
                    resultado.Append(' ');
                espacioPrevio = true;
                continue;
            }

            resultado.Append(char.ToLowerInvariant(c));
            espacioPrevio = false;
        }

        return resultado.ToString().TrimEnd().Normalize(NormalizationForm.FormC);
    }
}
