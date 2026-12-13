using Application.Common.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Core.Exceptions;

namespace Application.Features.Ofertas.Services;

/// <summary>HU-07.2: negociaciones de una conversación, la más reciente al final (para la tarjeta del chat).</summary>
public class ListarOfertasConversacion : IListarOfertasConversacion
{
    private readonly IOfertaRepository _repository;
    private readonly IOperadorNegociacion _operador;
    private readonly ICurrentUserService _currentUser;

    public ListarOfertasConversacion(IOfertaRepository repository, IOperadorNegociacion operador, ICurrentUserService currentUser)
    {
        _repository = repository;
        _operador = operador;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<OfertaDto>> EjecutarAsync(Guid conversacionId, CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var conversacion = await _repository.ObtenerConversacionAsync(conversacionId, cancellationToken)
            ?? throw new NotFoundException("La conversación no existe.");
        if (!conversacion.EsParticipante(usuarioId))
            throw new ForbiddenException("No participas en esta conversación.");

        var publicacion = await _repository.ObtenerPublicacionAsync(conversacion.PublicacionId, cancellationToken)
            ?? throw new NotFoundException("La publicación no existe.");

        var negociaciones = await _operador.CargarAsync(conversacion, publicacion.Precio ?? 0m, bloquear: false, cancellationToken);
        return await _operador.ADtosAsync(negociaciones, publicacion, cancellationToken);
    }
}
