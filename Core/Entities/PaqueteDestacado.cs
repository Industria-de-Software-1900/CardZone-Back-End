namespace Core.Entities;

/// <summary>Tabla paquete_destacado ([DB] HU-11.1): catálogo de 3, 7 y 15 días; el precio vive en configuracion_precio.</summary>
public class PaqueteDestacado
{
    private PaqueteDestacado() { }

    public short Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public short Dias { get; private set; }
    public string ClavePrecio { get; private set; } = string.Empty;
    public bool Activo { get; private set; }
}
