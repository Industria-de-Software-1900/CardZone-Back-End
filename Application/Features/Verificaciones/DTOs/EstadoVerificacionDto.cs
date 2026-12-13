namespace Application.Features.Verificaciones.DTOs;

/// <summary>
/// Estado de la verificación que ve el vendedor (HU-04.2): Pendiente, Verificada o Rechazada (con motivo).
/// </summary>
public record EstadoVerificacionDto(string Estado, string? Motivo);

public static class EstadosVerificacionArticulo
{
    public const string Pendiente = "Pendiente";
    public const string Verificada = "Verificada";
    public const string Rechazada = "Rechazada";
}
