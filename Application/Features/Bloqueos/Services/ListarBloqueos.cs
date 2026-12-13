using Application.Common.Interfaces;
using Application.Features.Bloqueos.DTOs;
using Application.Features.Bloqueos.Interfaces;

namespace Application.Features.Bloqueos.Services;

/// <summary>HU-07.3: personas que el usuario bloqueó.</summary>
public class ListarBloqueos : IListarBloqueos
{
    private readonly IBloqueosReadRepository _repository;
    private readonly ICurrentUserService _currentUser;

    public ListarBloqueos(IBloqueosReadRepository repository, ICurrentUserService currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public Task<IReadOnlyList<UsuarioBloqueadoDto>> EjecutarAsync(CancellationToken cancellationToken = default) =>
        _repository.ListarAsync(_currentUser.ObtenerUsuarioIdObligatorio(), cancellationToken);
}
