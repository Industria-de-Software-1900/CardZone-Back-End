using Application.Common.Interfaces;
using Application.Features.Notificaciones.Interfaces;

namespace Application.Features.Notificaciones.Services;

public class MarcarTodasNotificacionesLeidas : IMarcarTodasNotificacionesLeidas
{
    private readonly INotificacionWriteRepository _writeRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;

    public MarcarTodasNotificacionesLeidas(
        INotificacionWriteRepository writeRepository,
        ICurrentUserService currentUser,
        TimeProvider timeProvider)
    {
        _writeRepository = writeRepository;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public Task EjecutarAsync(CancellationToken cancellationToken = default) =>
        _writeRepository.MarcarTodasLeidasAsync(
            _currentUser.ObtenerUsuarioIdObligatorio(), _timeProvider.GetUtcNow(), cancellationToken);
}
