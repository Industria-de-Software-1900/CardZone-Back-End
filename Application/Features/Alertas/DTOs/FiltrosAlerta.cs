using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Features.Alertas.DTOs;

/// <summary>
/// Contenido de alerta_busqueda.filtros (jsonb), con las mismas claves que el seed:
/// {"categoria": "cartas-tcg", "condicion": ["NM", "LP"], "ciudad": "Tegucigalpa"}. Las claves ausentes no filtran.
/// </summary>
public record FiltrosAlerta(
    [property: JsonPropertyName("categoria")] string? Categoria,
    [property: JsonPropertyName("condicion")] IReadOnlyList<string>? Condicion,
    [property: JsonPropertyName("ciudad")] string? Ciudad)
{
    private static readonly JsonSerializerOptions Opciones = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public string ToJson() => JsonSerializer.Serialize(this, Opciones);

    public static FiltrosAlerta DesdeJson(string? json) =>
        string.IsNullOrWhiteSpace(json)
            ? new FiltrosAlerta(null, null, null)
            : JsonSerializer.Deserialize<FiltrosAlerta>(json, Opciones) ?? new FiltrosAlerta(null, null, null);
}
