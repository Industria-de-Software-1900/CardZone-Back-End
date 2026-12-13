using Core.Entities;

namespace Application.Features.Mensajes.Interfaces;

public interface IMensajeRepository
{
    void Agregar(Mensaje mensaje);

    /// <summary>Marca como leídos los mensajes del otro participante que el lector aún no había leído.</summary>
    Task<int> MarcarLeidosAsync(
        Guid conversacionId, Guid lectorId, DateTimeOffset ahora, CancellationToken cancellationToken = default);
}
