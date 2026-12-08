namespace Core.Constants;

/// <summary>Valores del CHECK de detalle_videojuego.region.</summary>
public static class RegionesVideojuego
{
    public const string NtscU = "NTSC-U";
    public const string NtscJ = "NTSC-J";
    public const string Pal = "PAL";
    public const string Libre = "Libre";

    public static readonly IReadOnlyList<string> Todas = [NtscU, NtscJ, Pal, Libre];
}
