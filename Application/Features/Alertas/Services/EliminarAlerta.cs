using Application.Common.Interfaces;
using Application.Features.Alertas.Interfaces;
using Core.Exceptions;

namespace Application.Features.Alertas.Services;

/// <summary>HU-03.4: borra una alerta propia.</summary>
public class EliminarAlerta : IEliminarAlerta
{
    private readonly IAlertaBusquedaRepository _repository;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public EliminarAlerta(IAlertaBusquedaRepository repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task EjecutarAsync(Guid alertaId, CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var alerta = await _repository.ObtenerPropiaAsync(alertaId, usuarioId, cancellationToken)
            ?? throw new NotFoundException("La alerta no existe.");

        _repository.Eliminar(alerta);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
