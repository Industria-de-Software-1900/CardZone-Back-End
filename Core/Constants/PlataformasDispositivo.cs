namespace Core.Constants;

/// <summary>Valores del CHECK de dispositivo_usuario.plataforma.</summary>
public static class PlataformasDispositivo
{
    public const string Android = "Android";
    public const string iOS = "iOS";

    public static readonly IReadOnlyList<string> Todas = [Android, iOS];
}
