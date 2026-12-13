using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using FluentValidation;

namespace Application.Features.Notificaciones.Services;

public class ListarNotificaciones : IListarNotificaciones
{
    private readonly IValidator<ListarNotificacionesQuery> _validator;
    private readonly INotificacionReadRepository _readRepository;
    private readonly ICurrentUserService _currentUser;

    public ListarNotificaciones(
        IValidator<ListarNotificacionesQuery> validator,
        INotificacionReadRepository readRepository,
        ICurrentUserService currentUser)
    {
        _validator = validator;
        _readRepository = readRepository;
        _currentUser = currentUser;
    }

    public async Task<PaginadoResponse<NotificacionDto>> EjecutarAsync(
        ListarNotificacionesQuery query,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);
        return await _readRepository.ListarAsync(_currentUser.ObtenerUsuarioIdObligatorio(), query, cancellationToken);
    }
}
