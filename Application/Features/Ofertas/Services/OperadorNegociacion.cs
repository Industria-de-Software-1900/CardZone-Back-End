using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Core.Entities;
using Core.Exceptions;
using Core.Rules;
using Microsoft.Extensions.Logging;

namespace Application.Features.Ofertas.Services;

public class OperadorNegociacion : IOperadorNegociacion
{
    private readonly IOfertaRepository _repository;
    private readonly IPublicadorChatOfertas _chat;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OperadorNegociacion> _logger;

    public OperadorNegociacion(
        IOfertaRepository repository,
        IPublicadorChatOfertas chat,
        TimeProvider timeProvider,
        ILogger<OperadorNegociacion> logger)
    {
        _repository = repository;
        _chat = chat;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<NegociacionOferta>> CargarAsync(
        Conversacion conversacion, decimal precioPublicado, bool bloquear, CancellationToken cancellationToken = default)
    {
        if (bloquear)
            await _repository.BloquearConversacionAsync(conversacion.Id, cancellationToken);

        var ofertas = await _repository.ListarDeConversacionAsync(conversacion.Id, cancellationToken);
        return NegociacionOferta.Agrupar(conversacion, ofertas, precioPublicado);
    }

    public async Task<(NegociacionOferta Negociacion, PublicacionParaOferta Publicacion)> CargarPorOfertaAsync(
        Guid ofertaId, bool bloquear, CancellationToken cancellationToken = default)
    {
        // La oferta se lee después del bloqueo: si se cargara antes, EF no la refrescaría.
        var conversacionId = await _repository.ObtenerConversacionIdDeOfertaAsync(ofertaId, cancellationToken)
            ?? throw new NotFoundException("La oferta no existe.");
        var conversacion = await _repository.ObtenerConversacionAsync(conversacionId, cancellationToken)
            ?? throw new NotFoundException("La conversación de la oferta no existe.");
        var publicacion = await _repository.ObtenerPublicacionAsync(conversacion.PublicacionId, cancellationToken)
            ?? throw new NotFoundException("La publicación de la oferta no existe.");

        var negociaciones = await CargarAsync(conversacion, publicacion.Precio ?? 0m, bloquear, cancellationToken);
        var negociacion = negociaciones.First(n => n.Rondas.Any(r => r.Id == ofertaId));
        return (negociacion, publicacion);
    }

    public async Task<IReadOnlyList<OfertaDto>> ADtosAsync(
        IReadOnlyList<NegociacionOferta> negociaciones, PublicacionParaOferta publicacion, CancellationToken cancellationToken = default)
    {
        var ahora = _timeProvider.GetUtcNow();
        var pedidos = await _repository.ObtenerPedidosDeOfertasAsync(
            negociaciones.Select(n => n.Actual.Id).ToList(), cancellationToken);

        return negociaciones.Select(n => new OfertaDto(
                n.Actual.Id,
                publicacion.Id,
                n.Conversacion.Id,
                n.Conversacion.CompradorId,
                n.Conversacion.VendedorId,
                n.PrecioPublicado,
                n.Actual.Monto,
                n.EstadoVisible(ahora),
                n.Rondas.Select(r => new RondaOfertaDto(r.AutorId, r.Monto, r.CreadaEn)).ToList(),
                n.VenceEn(ahora),
                pedidos.TryGetValue(n.Actual.Id, out var pedidoId) ? pedidoId : null,
                n.Primera.CreadaEn,
                new PublicacionOfertaDto(publicacion.Titulo, publicacion.FotoUrl)))
            .ToList();
    }

    public async Task PublicarEnChatAsync(Oferta oferta, Guid autorId, string texto, CancellationToken cancellationToken = default)
    {
        try
        {
            await _chat.PublicarAsync(
                new MensajeOfertaChat(oferta.ConversacionId, autorId, oferta.Id, texto, _timeProvider.GetUtcNow()),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "No se pudo publicar en el chat el cambio de la oferta {OfertaId}.", oferta.Id);
        }
    }
}
