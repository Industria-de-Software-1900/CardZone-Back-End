using Application.Common.Interfaces;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;

namespace Application.Features.Mensajes.Services;

/// <summary>HU-07.1: encabezado del chat (anuncio fijo e interlocutor).</summary>
public class ObtenerConversacion : IObtenerConversacion
{
    private readonly IConversacionesReadRepository _repository;
    private readonly ICurrentUserService _currentUser;

    public ObtenerConversacion(IConversacionesReadRepository repository, ICurrentUserService currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<ConversacionDto> EjecutarAsync(Guid conversacionId, CancellationToken cancellationToken = default) =>
        await _repository.ObtenerAsync(conversacionId, _currentUser.ObtenerUsuarioIdObligatorio(), cancellationToken)
        ?? throw ObtenedorConversacionParticipante.NoEncontrada(conversacionId);
}
