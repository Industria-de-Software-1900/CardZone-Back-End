namespace Core.Constants;

/// <summary>Valores de preferencia_notificacion.canal: por dónde se avisa al usuario.</summary>
public static class CanalesNotificacion
{
    /// <summary>Aviso en vivo dentro de la app (SignalR). La notificación se guarda siempre.</summary>
    public const string App = "App";
    public const string Correo = "Correo";
    public const string Push = "Push";

    public static readonly IReadOnlyList<string> Todos = [App, Correo, Push];
}
