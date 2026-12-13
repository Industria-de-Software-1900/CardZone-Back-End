using Application.Features.Alertas.DTOs;

namespace Application.Features.Alertas.Interfaces;

public interface IListarAlertas
{
    Task<IReadOnlyList<AlertaDto>> EjecutarAsync(CancellationToken cancellationToken = default);
}
