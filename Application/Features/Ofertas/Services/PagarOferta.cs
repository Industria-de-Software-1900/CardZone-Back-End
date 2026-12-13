using Application.Common.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using Core.Constants;
using Core.Exceptions;
using Core.Rules;

namespace Application.Features.Ofertas.Services;

/// <summary>
/// HU-07.2 (decisión: aceptar no crea el pedido): el comprador hace el checkout de una oferta Aceptada y el pedido
/// se crea al monto acordado con pedido.oferta_id = la ronda aceptada (CrearPedido de HU-05.1 reserva la publicación).
/// </summary>
public class PagarOferta : IPagarOferta
{
    private readonly IOfertasReadRepository _lectura;
    private readonly ICrearPedido _crearPedido;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;

    public PagarOferta(
        IOfertasReadRepository lectura,
        ICrearPedido crearPedido,
        ICurrentUserService currentUser,
        TimeProvider timeProvider)
    {
        _lectura = lectura;
        _crearPedido = crearPedido;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<PedidoCreadoResponse> EjecutarAsync(
        Guid ofertaId,
        PagarOfertaRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var conversacionId = await _lectura.ObtenerConversacionDeOfertaAsync(ofertaId, cancellationToken)
            ?? throw GestorNegociacion.OfertaNoEncontrada(ofertaId);
        var contexto = await _lectura.ObtenerContextoAsync(conversacionId, cancellationToken)
            ?? throw GestorNegociacion.OfertaNoEncontrada(ofertaId);

        if (usuarioId != contexto.CompradorId)
            throw new ForbiddenException("Solo el comprador puede pagar esta oferta.");

        var negociacion = MapeoOferta.Negociaciones(contexto).First(n => n.Contiene(ofertaId));
        if (negociacion.EstadoVisible(_timeProvider.GetUtcNow()) != EstadosOferta.Aceptada)
            throw NegociacionOferta.Conflicto(CodigosOferta.OfertaNoAceptada, "Solo se puede pagar una oferta aceptada.");

        var pedidoExistente = negociacion.Rondas
            .Select(r => contexto.PedidoPorOferta.TryGetValue(r.Id, out var id) ? id : (Guid?)null)
            .FirstOrDefault(id => id is not null);
        if (pedidoExistente is not null)
        {
            throw new ConflictoEstadoException(
                CodigosOferta.PedidoExistente,
                "Ya existe un pedido para esta oferta.",
                new Dictionary<string, object?> { ["pedidoId"] = pedidoExistente });
        }

        var aceptada = negociacion.Ultima;
        return await _crearPedido.EjecutarDesdeOfertaAsync(
            usuarioId,
            new CrearPedidoRequest(contexto.PublicacionId, request.MetodoPago, request.TipoEntrega, request.PuntoEncuentro),
            new OfertaAceptada(aceptada.Id, aceptada.Monto),
            cancellationToken);
    }
}
