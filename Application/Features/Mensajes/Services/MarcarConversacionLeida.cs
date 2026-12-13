using Application.Common.Interfaces;
using Application.Features.Mensajes.Interfaces;

namespace Application.Features.Mensajes.Services;

/// <summary>HU-07.1: el usuario abrió el chat; los mensajes del otro quedan leídos.</summary>
public class MarcarConversacionLeida : IMarcarConversacionLeida
{
    private readonly IConversacionesReadRepository _lectura;
    private readonly IMensajeRepository _mensajes;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;

    public MarcarConversacionLeida(
        IConversacionesReadRepository lectura,
        IMensajeRepository mensajes,
        ICurrentUserService currentUser,
        TimeProvider timeProvider)
    {
        _lectura = lectura;
        _mensajes = mensajes;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task EjecutarAsync(Guid conversacionId, CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        if (!await _lectura.EsParticipanteAsync(conversacionId, usuarioId, cancellationToken))
            throw ObtenedorConversacionParticipante.NoEncontrada(conversacionId);

        await _mensajes.MarcarLeidosAsync(conversacionId, usuarioId, _timeProvider.GetUtcNow(), cancellationToken);
    }
}
