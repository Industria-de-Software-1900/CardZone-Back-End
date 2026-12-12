using Core.Constants;
using Core.Exceptions;

namespace Core.Entities;

/// <summary>
/// Calificación (1 a 5) que un participante de un pedido completado le da al otro (HU-08.1).
/// </summary>
public class Resena
{
    public const short EstrellasMinima = 1;
    public const short EstrellasMaxima = 5;
    public const int ComentarioMaximo = 500;

    public Guid Id { get; set; }
    public Guid PedidoId { get; set; }
    public Guid AutorId { get; set; }
    public Guid CalificadoId { get; set; }

    /// <summary>Papel del calificado en el pedido: Vendedor o Comprador.</summary>
    public string RolCalificado { get; set; } = string.Empty;

    public short Estrellas { get; set; }
    public string? Comentario { get; set; }
    public DateTimeOffset CreadoEn { get; set; }

    /// <summary>
    /// Reglas de EP-08: el autor debe ser el comprador o el vendedor del pedido, y el pedido debe estar
    /// Completado. El calificado es siempre la contraparte.
    /// </summary>
    public static Resena Crear(
        Pedido pedido,
        Guid autorId,
        short estrellas,
        string? comentario,
        DateTimeOffset ahora)
    {
        var esComprador = pedido.CompradorId == autorId;
        var esVendedor = pedido.VendedorId == autorId;

        if (!esComprador && !esVendedor)
            throw new ForbiddenException("Solo quienes participaron en el pedido pueden calificarlo.");

        if (pedido.Estado != EstadosPedido.Completado)
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.PedidoNoCompletado,
                $"Solo se puede calificar un pedido completado; su estado actual es {pedido.Estado}.");
        }

        return new Resena
        {
            Id = Guid.NewGuid(),
            PedidoId = pedido.Id,
            AutorId = autorId,
            CalificadoId = esComprador ? pedido.VendedorId : pedido.CompradorId,
            RolCalificado = esComprador ? RolesResena.Vendedor : RolesResena.Comprador,
            Estrellas = estrellas,
            Comentario = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim(),
            CreadoEn = ahora
        };
    }
}
