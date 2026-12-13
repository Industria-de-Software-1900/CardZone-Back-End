using Application.Features.Mensajes.DTOs;

namespace Application.Features.Mensajes.Interfaces;

/// <summary>Entrega en vivo un mensaje a todas las conexiones abiertas de los usuarios (SignalR en Infrastructure).</summary>
public interface IDifusorMensajesChat
{
    Task DifundirAsync(IReadOnlyList<Guid> usuarios, MensajeDto mensaje, CancellationToken cancellationToken = default);
}
