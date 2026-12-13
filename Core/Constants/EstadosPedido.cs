namespace Core.Constants;

/// <summary>
/// Valores del CHECK de pedido.estado.
/// </summary>
public static class EstadosPedido
{
    public const string Pendiente = "Pendiente";
    public const string Pagado = "Pagado";
    public const string Enviado = "Enviado";
    public const string EnPuntoEntrega = "EnPuntoEntrega";
    public const string Recibido = "Recibido";
    public const string Completado = "Completado";
    public const string Cancelado = "Cancelado";
    public const string EnDisputa = "EnDisputa";

    public static readonly IReadOnlyList<string> Todos =
        [Pendiente, Pagado, Enviado, EnPuntoEntrega, Recibido, Completado, Cancelado, EnDisputa];

    /// <summary>
    /// Estados de un pedido que aún no termina: bloquean editar o eliminar la publicación (HU-02.4).
    /// </summary>
    public static readonly IReadOnlyList<string> EnCurso =
        [Pendiente, Pagado, Enviado, EnPuntoEntrega, Recibido, EnDisputa];
}
