using Core.Exceptions;

namespace Core.Entities;

/// <summary>
/// HU-15.5: un valor de precio para una clave (ej. destacado.7d). Cada cambio es una fila nueva,
/// así que la tabla guarda el historial; el vigente es el último con vigente_desde &lt;= ahora.
/// </summary>
public class ConfiguracionPrecio
{
    public const string MonedaPorDefecto = "HNL";

    // Constructor privado requerido por EF Core
    private ConfiguracionPrecio() { }

    private ConfiguracionPrecio(string clave, decimal monto, DateTimeOffset vigenteDesde, Guid creadoPor)
    {
        if (string.IsNullOrWhiteSpace(clave))
            throw new DomainException("La clave del precio es obligatoria.");

        if (monto <= 0)
            throw new DomainException("El monto debe ser mayor a 0.");

        Clave = clave;
        Monto = monto;
        Moneda = MonedaPorDefecto;
        VigenteDesde = vigenteDesde;
        CreadoPor = creadoPor;
    }

    public int Id { get; private set; }
    public string Clave { get; private set; } = string.Empty;
    public decimal Monto { get; private set; }
    public string Moneda { get; private set; } = MonedaPorDefecto;
    public DateTimeOffset VigenteDesde { get; private set; }
    public Guid? CreadoPor { get; private set; }

    public static ConfiguracionPrecio Crear(string clave, decimal monto, DateTimeOffset vigenteDesde, Guid creadoPor)
        => new(clave, monto, vigenteDesde, creadoPor);
}
