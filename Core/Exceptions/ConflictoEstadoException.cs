namespace Core.Exceptions;

/// <summary>
/// La operación no es posible en el estado actual del recurso (se traduce a 409 con código).
/// </summary>
public class ConflictoEstadoException : ReglaNegocioException
{
    public const string EstadoInvalido = "ESTADO_INVALIDO";
    public const string PedidoEnCurso = "PEDIDO_EN_CURSO";
    public const string PedidoNoCompletado = "PEDIDO_NO_COMPLETADO";
    public const string ResenaDuplicada = "RESENA_DUPLICADA";
    public const string DestacadoActivo = "DESTACADO_ACTIVO";
    public const string ReporteAbierto = "REPORTE_ABIERTO";

    public ConflictoEstadoException(string codigo, string message) : base(codigo, message) { }

    /// <summary>Datos extra para el cliente (p. ej. conversacionId en OfertaActivaExistente).</summary>
    public ConflictoEstadoException(string codigo, string message, IReadOnlyDictionary<string, object?> datos)
        : base(codigo, message)
    {
        Datos = datos;
    }

    public IReadOnlyDictionary<string, object?> Datos { get; } = new Dictionary<string, object?>();
}
