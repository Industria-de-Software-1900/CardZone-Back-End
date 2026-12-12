namespace Infrastructure.Pagos;

/// <summary>Revisión periódica de comprobantes sin respuesta del vendedor (HU-10.1).</summary>
public class AlertasPagosOptions
{
    public const string SectionName = "AlertasPagos";

    public bool Habilitado { get; set; } = true;

    /// <summary>Cada cuánto se revisan los plazos vencidos.</summary>
    public int IntervaloMinutos { get; set; } = 60;
}
