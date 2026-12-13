using Application.Common.Interfaces;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using FluentValidation;

namespace Application.Features.Mensajes.Services;

/// <summary>HU-07.1: historial reciente del chat, del más antiguo al más nuevo.</summary>
public class ListarMensajes : IListarMensajes
{
    private readonly IConversacionesReadRepository _repository;
    private readonly IValidator<ListarMensajesQuery> _validator;
    private readonly ICurrentUserService _currentUser;

    public ListarMensajes(
        IConversacionesReadRepository repository,
        IValidator<ListarMensajesQuery> validator,
        ICurrentUserService currentUser)
    {
        _repository = repository;
        _validator = validator;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<MensajeDto>> EjecutarAsync(
        Guid conversacionId,
        ListarMensajesQuery query,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        if (!await _repository.EsParticipanteAsync(conversacionId, usuarioId, cancellationToken))
            throw ObtenedorConversacionParticipante.NoEncontrada(conversacionId);

        return await _repository.ListarMensajesAsync(conversacionId, query.Limite, cancellationToken);
    }
}
