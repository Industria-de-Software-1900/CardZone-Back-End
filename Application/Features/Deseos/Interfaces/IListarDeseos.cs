using Application.Common.DTOs;
using Application.Features.Deseos.DTOs;

namespace Application.Features.Deseos.Interfaces;

public interface IListarDeseos
{
    Task<PaginadoResponse<DeseoDto>> EjecutarAsync(ListarDeseosQuery query, CancellationToken cancellationToken = default);
}
