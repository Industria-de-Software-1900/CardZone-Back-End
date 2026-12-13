using Application.Common.Interfaces;
using Application.Features.Deseos.Interfaces;

namespace Application.Features.Deseos.Services;

/// <summary>HU-03.4: quita la publicación de la lista de deseos. Si no estaba, no falla (idempotente).</summary>
public class QuitarDeseo : IQuitarDeseo
{
    private readonly IListaDeseosRepository _repository;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public QuitarDeseo(IListaDeseosRepository repository, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task EjecutarAsync(Guid publicacionId, CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        var deseo = await _repository.ObtenerAsync(usuarioId, publicacionId, cancellationToken);
        if (deseo is null)
            return;

        _repository.Eliminar(deseo);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
