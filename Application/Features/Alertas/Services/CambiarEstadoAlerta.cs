using Application.Common.Interfaces;
using Application.Features.Alertas.DTOs;
using Application.Features.Alertas.Interfaces;
using Core.Exceptions;
using Core.Rules;

namespace Application.Features.Alertas.Services;

/// <summary>HU-03.4: activa o pausa una alerta propia; activar respeta el máximo de 10 activas.</summary>
public class CambiarEstadoAlerta : ICambiarEstadoAlerta
{
    private readonly IAlertaBusquedaRepository _repository;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public CambiarEstadoAlerta(IAlertaBusquedaRepository repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<AlertaDto> EjecutarAsync(
        Guid alertaId,
        CambiarEstadoAlertaRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var alerta = await _repository.ObtenerPropiaAsync(alertaId, usuarioId, cancellationToken)
            ?? throw new NotFoundException("La alerta no existe.");

        if (request.Activa && !alerta.Activa)
            LimiteAlertas.ValidarNuevaActiva(await _repository.ContarActivasAsync(usuarioId, cancellationToken));

        if (alerta.Activa != request.Activa)
        {
            alerta.CambiarActiva(request.Activa);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return MapeoAlertas.ADto(alerta);
    }
}
