using Application.Features.Bloqueos.DTOs;

namespace Application.Features.Bloqueos.Interfaces;

public interface IListarBloqueos
{
    Task<IReadOnlyList<UsuarioBloqueadoDto>> EjecutarAsync(CancellationToken cancellationToken = default);
}
