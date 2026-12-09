namespace Core.Constants;

/// <summary>Valores del CHECK de publicacion.modalidad.</summary>
public static class ModalidadesPublicacion
{
    public const string Venta = "Venta";
    public const string Trade = "Trade";
    public const string VentaTrade = "VentaTrade";

    public static readonly IReadOnlyList<string> Todas = [Venta, Trade, VentaTrade];
}
