using Application.Common.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Core.Exceptions;

namespace Application.Features.Ofertas.Services;

/// <summary>HU-07.2: la negociación de una oferta (R10: solo comprador y vendedor).</summary>
public class ObtenerOferta : IObtenerOferta
{
    private readonly IOperadorNegociacion _operador;
    private readonly ICurrentUserService _currentUser;

    public ObtenerOferta(IOperadorNegociacion operador, ICurrentUserService currentUser)
    {
        _operador = operador;
        _currentUser = currentUser;
    }

    public async Task<OfertaDto> EjecutarAsync(Guid ofertaId, CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var (negociacion, publicacion) = await _operador.CargarPorOfertaAsync(ofertaId, bloquear: false, cancellationToken);
        if (!negociacion.Conversacion.EsParticipante(usuarioId))
            throw new ForbiddenException("No participas en esta oferta.");

        return (await _operador.ADtosAsync([negociacion], publicacion, cancellationToken))[0];
    }
}
