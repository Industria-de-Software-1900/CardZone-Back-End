namespace Application.Features.Mensajes.Interfaces;

public interface IMarcarConversacionLeida
{
    Task EjecutarAsync(Guid conversacionId, CancellationToken cancellationToken = default);
}
