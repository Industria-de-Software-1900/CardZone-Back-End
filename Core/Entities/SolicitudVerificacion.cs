using Core.Enums;
using Core.Exceptions;

namespace Core.Entities;

/// <summary>
/// Tabla solicitud_verificacion (HU-04.2): el vendedor pide verificar una publicación y un verificador la revisa.
/// Pendiente → EnRevision (al abrirla un verificador, queda asignada) → Resuelta (al registrar el reporte).
/// </summary>
public class SolicitudVerificacion
{
    private SolicitudVerificacion() { }

    public Guid Id { get; private set; }
    public Guid PublicacionId { get; private set; }
    public Guid SolicitanteId { get; private set; }
    public Guid? AsignadoA { get; private set; }
    public EstadoSolicitudVerificacion Estado { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset? ResueltoEn { get; private set; }

    public bool EstaAbierta =>
        Estado is EstadoSolicitudVerificacion.Pendiente or EstadoSolicitudVerificacion.EnRevision;

    public static SolicitudVerificacion Crear(Guid publicacionId, Guid solicitanteId, DateTimeOffset ahora) => new()
    {
        Id = Guid.NewGuid(),
        PublicacionId = publicacionId,
        SolicitanteId = solicitanteId,
        Estado = EstadoSolicitudVerificacion.Pendiente,
        CreadoEn = ahora
    };

    /// <summary>El verificador la toma: queda EnRevision y asignada a él. Abrirla de nuevo él mismo no cambia nada.</summary>
    public void TomarEnRevision(Guid verificadorId)
    {
        ValidarAtendiblePor(verificadorId);
        Estado = EstadoSolicitudVerificacion.EnRevision;
        AsignadoA = verificadorId;
    }

    /// <summary>Cierra la solicitud con el reporte del verificador.</summary>
    public void Resolver(Guid verificadorId, DateTimeOffset ahora)
    {
        ValidarAtendiblePor(verificadorId);
        Estado = EstadoSolicitudVerificacion.Resuelta;
        AsignadoA = verificadorId;
        ResueltoEn = ahora;
    }

    private void ValidarAtendiblePor(Guid verificadorId)
    {
        if (!EstaAbierta)
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.EstadoInvalido,
                $"La solicitud de verificación ya está {Estado}.");
        }

        if (AsignadoA is not null && AsignadoA != verificadorId)
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.EstadoInvalido,
                "Otro verificador ya está revisando esta solicitud.");
        }
    }
}
