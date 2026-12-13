using Application.Features.Mensajes.DTOs;

namespace Application.Features.Mensajes.Interfaces;

public interface IAbrirConversacion
{
    Task<AbrirConversacionResultado> EjecutarAsync(AbrirConversacionRequest request, CancellationToken cancellationToken = default);
}
