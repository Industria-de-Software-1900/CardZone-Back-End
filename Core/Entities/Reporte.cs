using Core.Constants;
using Core.Exceptions;

namespace Core.Entities;

/// <summary>
/// Tabla reporte (HU-08.2): denuncia de estafa o contenido indebido contra un usuario o una publicación.
/// Nace Pendiente; la cola de moderación (HU-15.2) la resuelve o la descarta.
/// Un autor solo puede tener un reporte Pendiente por objetivo (índice uq_reporte_abierto).
/// </summary>
public class Reporte
{
    public const int ComentarioMaximo = 500;

    // Constructor privado requerido por EF Core
    private Reporte() { }

    public Guid Id { get; private set; }
    public Guid AutorId { get; private set; }
    public string TipoObjetivo { get; private set; } = string.Empty;
    public Guid ObjetivoId { get; private set; }
    public string Motivo { get; private set; } = string.Empty;
    public string? Comentario { get; private set; }
    public string Estado { get; private set; } = EstadosReporte.Pendiente;
    public Guid? ResueltoPor { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset? ResueltoEn { get; private set; }

    /// <param name="duenoObjetivoId">
    /// A quién se está denunciando en el fondo: el propio usuario reportado, o el vendedor de la publicación reportada.
    /// Si es el autor, es un reporte a uno mismo.
    /// </param>
    public static Reporte Crear(
        Guid autorId,
        string tipoObjetivo,
        Guid objetivoId,
        Guid duenoObjetivoId,
        string motivo,
        string? comentario,
        DateTimeOffset ahora)
    {
        if (!TiposObjetivoReporte.Todos.Contains(tipoObjetivo))
            throw new DomainException($"El tipo de objetivo debe ser uno de: {string.Join(", ", TiposObjetivoReporte.Todos)}.");

        if (!MotivosReporte.Todos.Contains(motivo))
            throw new DomainException($"El motivo debe ser uno de: {string.Join(", ", MotivosReporte.Todos)}.");

        if (duenoObjetivoId == autorId)
        {
            throw new DomainException(tipoObjetivo == TiposObjetivoReporte.Usuario
                ? "No puedes reportarte a ti mismo."
                : "No puedes reportar tu propia publicación.");
        }

        return new Reporte
        {
            Id = Guid.NewGuid(),
            AutorId = autorId,
            TipoObjetivo = tipoObjetivo,
            ObjetivoId = objetivoId,
            Motivo = motivo,
            Comentario = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim(),
            Estado = EstadosReporte.Pendiente,
            CreadoEn = ahora
        };
    }
}
