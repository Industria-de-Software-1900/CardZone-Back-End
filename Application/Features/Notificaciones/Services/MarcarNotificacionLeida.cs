using Application.Common.Interfaces;
using Application.Features.Notificaciones.Interfaces;
using Core.Exceptions;

namespace Application.Features.Notificaciones.Services;

public class MarcarNotificacionLeida : IMarcarNotificacionLeida
{
    private readonly INotificacionWriteRepository _writeRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public MarcarNotificacionLeida(
        INotificacionWriteRepository writeRepository,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _writeRepository = writeRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task EjecutarAsync(Guid notificacionId, CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        // Una notificación ajena responde igual que una inexistente: no revela que existe.
        var notificacion = await _writeRepository.ObtenerDelUsuarioAsync(notificacionId, usuarioId, cancellationToken)
            ?? throw new NotFoundException("La notificación no existe.");

        if (notificacion.EstaLeida)
            return;

        notificacion.MarcarLeida(_timeProvider.GetUtcNow());
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
