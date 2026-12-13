using Application.Features.Alertas.DTOs;

namespace Application.Features.Alertas.Interfaces;

public interface ICambiarEstadoAlerta
{
    Task<AlertaDto> EjecutarAsync(Guid alertaId, CambiarEstadoAlertaRequest request, CancellationToken cancellationToken = default);
}
