using System.Globalization;
using System.Text;

namespace Core.Rules;

/// <summary>
/// Normaliza texto para comparar sin distinguir mayúsculas ni tildes ("Pokémon" == "pokemon").
/// </summary>
public static class TextoNormalizado
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return string.Empty;

        var descompuesto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(descompuesto.Length);

        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                resultado.Append(c);
        }

        return resultado.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Palabras normalizadas, separadas por espacios o signos de puntuación.</summary>
    public static IReadOnlyList<string> Palabras(string? texto)
    {
        var normalizado = Normalizar(texto);
        var palabras = new List<string>();
        var actual = new StringBuilder();

        foreach (var c in normalizado)
        {
            if (char.IsLetterOrDigit(c))
            {
                actual.Append(c);
            }
            else if (actual.Length > 0)
            {
                palabras.Add(actual.ToString());
                actual.Clear();
            }
        }

        if (actual.Length > 0)
            palabras.Add(actual.ToString());

        return palabras;
    }
}
