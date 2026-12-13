namespace Core.Constants;

/// <summary>Valores del CHECK de oferta.estado ([DB] HU-07.2).</summary>
public static class EstadosOferta
{
    /// <summary>Espera la respuesta de la otra parte. En la API se muestra Pendiente o Contraofertada según quién la hizo.</summary>
    public const string Pendiente = "Pendiente";
    public const string Aceptada = "Aceptada";
    public const string Rechazada = "Rechazada";
    /// <summary>Cerrada porque la otra parte respondió con una oferta hija; en la API es Contraofertada si sigue abierta.</summary>
    public const string Contraofertada = "Contraofertada";
    public const string Vencida = "Vencida";
}
