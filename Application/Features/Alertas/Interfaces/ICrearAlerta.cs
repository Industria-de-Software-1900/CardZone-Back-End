using Application.Features.Alertas.DTOs;

namespace Application.Features.Alertas.Interfaces;

public interface ICrearAlerta
{
    Task<AlertaDto> EjecutarAsync(CrearAlertaRequest request, CancellationToken cancellationToken = default);
}
