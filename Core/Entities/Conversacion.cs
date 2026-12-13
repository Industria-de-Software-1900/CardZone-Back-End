using Core.Exceptions;

namespace Core.Entities;

/// <summary>
/// Tabla conversacion (HU-07.1): chat entre el comprador y el vendedor de una publicación (una por comprador).
/// No se borra: sirve como evidencia en disputas.
/// </summary>
public class Conversacion
{
    private Conversacion() { }

    public Guid Id { get; private set; }
    public Guid PublicacionId { get; private set; }
    public Guid CompradorId { get; private set; }
    public Guid VendedorId { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset? UltimoMensajeEn { get; private set; }

    public static Conversacion Crear(Guid publicacionId, Guid compradorId, Guid vendedorId, DateTimeOffset ahora)
    {
        if (compradorId == vendedorId)
            throw new DomainException("No puedes iniciar una conversación sobre tu propia publicación.");

        return new Conversacion
        {
            Id = Guid.NewGuid(),
            PublicacionId = publicacionId,
            CompradorId = compradorId,
            VendedorId = vendedorId,
            CreadoEn = ahora
        };
    }

    public bool EsParticipante(Guid usuarioId) => usuarioId == CompradorId || usuarioId == VendedorId;

    /// <summary>El otro participante; el usuario debe ser parte de la conversación.</summary>
    public Guid OtroParticipante(Guid usuarioId) => usuarioId == CompradorId ? VendedorId : CompradorId;

    public void RegistrarMensaje(DateTimeOffset enviadoEn) => UltimoMensajeEn = enviadoEn;
}
