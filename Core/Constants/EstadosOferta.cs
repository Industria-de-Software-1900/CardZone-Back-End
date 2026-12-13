namespace Core.Constants;

/// <summary>Valores del CHECK de oferta.estado (cada fila es una ronda de la negociación).</summary>
public static class EstadosOferta
{
    /// <summary>Ronda vigente, esperando respuesta de la otra parte.</summary>
    public const string Pendiente = "Pendiente";
    public const string Aceptada = "Aceptada";
    public const string Rechazada = "Rechazada";
    /// <summary>La otra parte respondió con otro monto (nueva fila hija).</summary>
    public const string Contraofertada = "Contraofertada";
    public const string Vencida = "Vencida";
}
