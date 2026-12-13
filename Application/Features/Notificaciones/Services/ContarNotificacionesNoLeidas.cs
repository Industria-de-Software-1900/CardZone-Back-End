using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;

namespace Application.Features.Notificaciones.Services;

public class ContarNotificacionesNoLeidas : IContarNotificacionesNoLeidas
{
    private readonly INotificacionReadRepository _readRepository;
    private readonly ICurrentUserService _currentUser;

    public ContarNotificacionesNoLeidas(INotificacionReadRepository readRepository, ICurrentUserService currentUser)
    {
        _readRepository = readRepository;
        _currentUser = currentUser;
    }

    public async Task<ContadorNoLeidasResponse> EjecutarAsync(CancellationToken cancellationToken = default) =>
        new(await _readRepository.ContarNoLeidasAsync(_currentUser.ObtenerUsuarioIdObligatorio(), cancellationToken));
}
