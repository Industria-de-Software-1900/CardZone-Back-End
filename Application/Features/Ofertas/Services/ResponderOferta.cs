using Application.Common.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Core.Entities;
using Core.Exceptions;
using Core.Rules;

namespace Application.Features.Ofertas.Services;

/// <summary>Resultado de aplicar una respuesta: la negociación como queda, la oferta y el texto para el chat.</summary>
public record RespuestaAplicada(NegociacionOferta Negociacion, Oferta Publicada, string Texto);

/// <summary>
/// Pasos comunes de aceptar, rechazar y contraofertar: bloquear la conversación, cerrar la oferta si venció
/// (y responder 409 OfertaVencida), validar el turno (R6, R9, R10) y publicar el cambio en el chat.
/// </summary>
public abstract class ResponderOferta
{
    private readonly IOperadorNegociacion _operador;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    protected ResponderOferta(
        IOperadorNegociacion operador, ICurrentUserService currentUser, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _operador = operador;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    protected IUnitOfWork UnitOfWork => _unitOfWork;

    /// <summary>True si esta respuesta ya se aplicó a la oferta y debe devolverse tal cual (R12).</summary>
    protected virtual bool YaAplicada(NegociacionOferta negociacion, Guid ofertaId) => false;

    /// <param name="aplicar">Aplica la respuesta a la negociación ya validada, dentro de la transacción.</param>
    protected async Task<OfertaDto> ResponderAsync(
        Guid ofertaId,
        Func<NegociacionOferta, PublicacionParaOferta, Guid, DateTimeOffset, CancellationToken, Task<RespuestaAplicada>> aplicar,
        CancellationToken cancellationToken)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var ahora = _timeProvider.GetUtcNow();

        NegociacionOferta? resultado = null;
        PublicacionParaOferta? publicacion = null;
        RespuestaAplicada? aplicada = null;
        Oferta? vencida = null;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var (negociacion, pub) = await _operador.CargarPorOfertaAsync(ofertaId, bloquear: true, ct);
            publicacion = pub;
            resultado = negociacion;

            if (!negociacion.Conversacion.EsParticipante(usuarioId))
                throw new ForbiddenException("Solo el comprador y el vendedor pueden responder esta oferta.");

            if (YaAplicada(negociacion, ofertaId))
                return;

            if (negociacion.Actual.Id == ofertaId && negociacion.Actual.EstaVencida(ahora))
            {
                negociacion.Actual.Vencer(ahora);
                await _unitOfWork.SaveChangesAsync(ct);
                vencida = negociacion.Actual;
                return;
            }

            if (negociacion.Actual.Id != ofertaId)
                throw new ConflictoEstadoException(NegociacionOferta.CodigoOfertaResuelta, "Esta oferta ya fue respondida.");

            negociacion.ValidarRespuesta(usuarioId);
            aplicada = await aplicar(negociacion, pub, usuarioId, ahora, ct);
            resultado = aplicada.Negociacion;
        }, cancellationToken);

        if (vencida is not null)
        {
            await _operador.PublicarEnChatAsync(vencida, usuarioId, TextosOfertaChat.Vencio, cancellationToken);
            throw new ConflictoEstadoException(NegociacionOferta.CodigoOfertaVencida, "Esta oferta venció sin respuesta.");
        }

        if (aplicada is not null)
            await _operador.PublicarEnChatAsync(aplicada.Publicada, usuarioId, aplicada.Texto, cancellationToken);

        return (await _operador.ADtosAsync([resultado!], publicacion!, cancellationToken))[0];
    }
}
