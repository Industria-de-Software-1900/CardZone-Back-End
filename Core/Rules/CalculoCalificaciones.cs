namespace Core.Rules;

public static class CalculoCalificaciones
{
    /// <summary>Promedio con 2 decimales (columna numeric(3,2)); null si todavía no hay reseñas.</summary>
    public static decimal? Promedio(int sumaEstrellases, int cantidad) =>
        cantidad <= 0
            ? null
            : Math.Round((decimal)sumaEstrellases / cantidad, 2, MidpointRounding.AwayFromZero);
}
