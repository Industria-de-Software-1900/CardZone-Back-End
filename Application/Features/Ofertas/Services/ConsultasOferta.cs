using Application.Common.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Core.Exceptions;

namespace Application.Features.Ofertas.Services;

/// <summary>HU-07.2: una oferta (cualquier id de sus rondas). Solo la ven el comprador y el vendedor (R10).</summary>
public class ObtenerOferta : IObtenerOferta
{
    private readonly IOfertasReadRepository _lectura;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;

    public ObtenerOferta(IOfertasReadRepository lectura, ICurrentUserService currentUser, TimeProvider timeProvider)
    {
        _lectura = lectura;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<OfertaDto> EjecutarAsync(Guid ofertaId, CancellationToken cancellationToken = default)
    {
        var conversacionId = await _lectura.ObtenerConversacionDeOfertaAsync(ofertaId, cancellationToken)
            ?? throw GestorNegociacion.OfertaNoEncontrada(ofertaId);
        var contexto = await _lectura.ObtenerContextoAsync(conversacionId, cancellationToken)
            ?? throw GestorNegociacion.OfertaNoEncontrada(ofertaId);

        ConsultasOferta.ValidarParticipante(contexto, _currentUser.ObtenerUsuarioIdObligatorio());

        var negociacion = MapeoOferta.Negociaciones(contexto).First(n => n.Contiene(ofertaId));
        return MapeoOferta.ADto(negociacion, contexto, _timeProvider.GetUtcNow());
    }
}

/// <summary>HU-07.2: ofertas de una conversación, la más reciente al final.</summary>
public class ListarOfertasConversacion : IListarOfertasConversacion
{
    private readonly IOfertasReadRepository _lectura;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;

    public ListarOfertasConversacion(IOfertasReadRepository lectura, ICurrentUserService currentUser, TimeProvider timeProvider)
    {
        _lectura = lectura;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<OfertaDto>> EjecutarAsync(Guid conversacionId, CancellationToken cancellationToken = default)
    {
        var contexto = await _lectura.ObtenerContextoAsync(conversacionId, cancellationToken)
            ?? throw new NotFoundException($"No se encontró la conversación '{conversacionId}'.");

        ConsultasOferta.ValidarParticipante(contexto, _currentUser.ObtenerUsuarioIdObligatorio());

        var ahora = _timeProvider.GetUtcNow();
        return MapeoOferta.Negociaciones(contexto).Select(n => MapeoOferta.ADto(n, contexto, ahora)).ToList();
    }
}

internal static class ConsultasOferta
{
    public static void ValidarParticipante(ContextoOfertas contexto, Guid usuarioId)
    {
        if (usuarioId != contexto.CompradorId && usuarioId != contexto.VendedorId)
            throw new ForbiddenException("Solo el comprador y el vendedor pueden ver estas ofertas.");
    }
}
