using Application.Common.Interfaces;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;

namespace Application.Features.Mensajes.Services;

/// <summary>HU-07.1: bandeja de conversaciones del usuario.</summary>
public class ListarConversaciones : IListarConversaciones
{
    private readonly IConversacionesReadRepository _repository;
    private readonly ICurrentUserService _currentUser;

    public ListarConversaciones(IConversacionesReadRepository repository, ICurrentUserService currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public Task<IReadOnlyList<ConversacionDto>> EjecutarAsync(CancellationToken cancellationToken = default) =>
        _repository.ListarAsync(_currentUser.ObtenerUsuarioIdObligatorio(), cancellationToken);
}
