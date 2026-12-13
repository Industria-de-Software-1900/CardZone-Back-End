using Application.Common.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Core.Rules;

namespace Application.Features.Ofertas.Services;

/// <summary>HU-07.2: rechaza la oferta vigente; el comprador puede volver a ofertar después.</summary>
public class RechazarOferta : ResponderOferta, IRechazarOferta
{
    public RechazarOferta(
        IOperadorNegociacion operador, ICurrentUserService currentUser, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        : base(operador, currentUser, unitOfWork, timeProvider)
    {
    }

    public Task<OfertaDto> EjecutarAsync(Guid ofertaId, CancellationToken cancellationToken = default) =>
        ResponderAsync(ofertaId, AplicarAsync, cancellationToken);

    private async Task<RespuestaAplicada> AplicarAsync(
        NegociacionOferta negociacion, PublicacionParaOferta publicacion, Guid usuarioId, DateTimeOffset ahora,
        CancellationToken cancellationToken)
    {
        negociacion.Actual.Rechazar(ahora);
        await UnitOfWork.SaveChangesAsync(cancellationToken);
        return new RespuestaAplicada(negociacion, negociacion.Actual, TextosOfertaChat.Rechazo);
    }
}
