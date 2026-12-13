using Application.Common.Interfaces;
using Application.Features.Deseos.Interfaces;
using Core.Entities;
using Core.Exceptions;

namespace Application.Features.Deseos.Services;

/// <summary>HU-03.4: guarda la publicación en la lista de deseos del usuario. Repetirlo no falla (idempotente).</summary>
public class AgregarDeseo : IAgregarDeseo
{
    private readonly IListaDeseosRepository _repository;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public AgregarDeseo(
        IListaDeseosRepository repository,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task EjecutarAsync(Guid publicacionId, CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        var vendedorId = await _repository.ObtenerVendedorPublicacionVigenteAsync(publicacionId, cancellationToken)
            ?? throw new NotFoundException("La publicación no existe.");

        if (vendedorId == usuarioId)
            throw new DomainException("No puedes agregar tu propia publicación a tu lista de deseos.");

        if (await _repository.ExisteAsync(usuarioId, publicacionId, cancellationToken))
            return;

        _repository.Agregar(ListaDeseo.Crear(usuarioId, publicacionId, _timeProvider.GetUtcNow()));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
