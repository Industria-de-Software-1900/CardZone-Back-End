using Application.Common.Interfaces;
using Application.Features.Bloqueos.Interfaces;

namespace Application.Features.Bloqueos.Services;

/// <summary>HU-07.3: quita el bloqueo. Si no estaba bloqueado, no falla.</summary>
public class DesbloquearUsuario : IDesbloquearUsuario
{
    private readonly IBloqueoRepository _repository;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public DesbloquearUsuario(IBloqueoRepository repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task EjecutarAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var bloqueo = await _repository.ObtenerAsync(_currentUser.ObtenerUsuarioIdObligatorio(), usuarioId, cancellationToken);
        if (bloqueo is null)
            return;

        _repository.Eliminar(bloqueo);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
