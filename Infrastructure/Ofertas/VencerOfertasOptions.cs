namespace Infrastructure.Ofertas;

/// <summary>Vencimiento de ofertas sin respuesta en 48 h (HU-07.2).</summary>
public class VencerOfertasOptions
{
    public const string SectionName = "VencerOfertas";

    public bool Habilitado { get; set; } = true;

    /// <summary>Cada cuánto se buscan ofertas vencidas. Entre vueltas, cada operación las detecta por su cuenta.</summary>
    public int IntervaloMinutos { get; set; } = 15;
}
