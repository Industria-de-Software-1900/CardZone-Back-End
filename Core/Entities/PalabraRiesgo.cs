namespace Core.Entities;

/// <summary>Tabla palabra_riesgo (HU-07.3): catálogo de palabras que marcan un mensaje como riesgoso (solo lectura).</summary>
public class PalabraRiesgo
{
    private PalabraRiesgo() { }

    public int Id { get; private set; }
    public string Palabra { get; private set; } = string.Empty;
    public bool Activa { get; private set; }
}
