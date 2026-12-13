using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;

namespace Application.Features.Notificaciones.Services;

public class ObtenerPreferenciasNotificacion : IObtenerPreferenciasNotificacion
{
    private readonly IPreferenciaNotificacionReadRepository _readRepository;
    private readonly ICurrentUserService _currentUser;

    public ObtenerPreferenciasNotificacion(
        IPreferenciaNotificacionReadRepository readRepository,
        ICurrentUserService currentUser)
    {
        _readRepository = readRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<PreferenciaNotificacionDto>> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var guardadas = await _readRepository.ListarAsync(_currentUser.ObtenerUsuarioIdObligatorio(), cancellationToken);
        return MapeoPreferencias.AResponse(guardadas);
    }
}
