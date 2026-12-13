using Application.Features.Bloqueos.DTOs;

namespace Application.Features.Bloqueos.Interfaces;

public interface IBloquearUsuario
{
    Task EjecutarAsync(BloquearUsuarioRequest request, CancellationToken cancellationToken = default);
}
