using Application.Common.DTOs;
using Application.Features.Resenas.DTOs;

namespace Application.Features.Resenas.Interfaces;

public interface IListarResenasUsuario
{
    Task<PaginadoResponse<ResenaDto>> EjecutarAsync(
        Guid usuarioId, ResenasQuery query, CancellationToken cancellationToken = default);
}
