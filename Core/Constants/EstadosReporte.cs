namespace Core.Constants;

/// <summary>Valores del CHECK de reporte.estado. HU-08.2 solo crea Pendiente; la cola de moderación (HU-15.2) los resuelve.</summary>
public static class EstadosReporte
{
    public const string Pendiente = "Pendiente";
    public const string Resuelto = "Resuelto";
    public const string Descartado = "Descartado";
}
