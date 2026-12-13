using Application.Common.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using Core.Constants;
using Core.Rules;

namespace Application.Features.Ofertas.Services;

/// <summary>
/// HU-07.2: acepta el último monto y crea el pedido a ese precio con el caso de uso de HU-05.1, en la misma
/// transacción (la publicación queda reservada). R12: aceptar dos veces devuelve la misma oferta y el mismo pedido.
/// </summary>
public class AceptarOferta : ResponderOferta, IAceptarOferta
{
    /// <summary>Con entrega en persona, el lugar se acuerda en el chat.</summary>
    public const string PuntoEncuentroPorAcordar = "Por acordar en el chat";

    private readonly ICrearPedido _crearPedido;

    public AceptarOferta(
        IOperadorNegociacion operador,
        ICrearPedido crearPedido,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
        : base(operador, currentUser, unitOfWork, timeProvider)
    {
        _crearPedido = crearPedido;
    }

    public Task<OfertaDto> EjecutarAsync(Guid ofertaId, CancellationToken cancellationToken = default) =>
        ResponderAsync(ofertaId, AplicarAsync, cancellationToken);

    protected override bool YaAplicada(NegociacionOferta negociacion, Guid ofertaId) =>
        negociacion.Actual.Id == ofertaId && negociacion.Actual.Estado == EstadosOferta.Aceptada;

    private async Task<RespuestaAplicada> AplicarAsync(
        NegociacionOferta negociacion, PublicacionParaOferta publicacion, Guid usuarioId, DateTimeOffset ahora,
        CancellationToken cancellationToken)
    {
        ReglasPublicacionOferta.ValidarAbierta(publicacion);

        var actual = negociacion.Actual;
        actual.Aceptar(ahora);
        await UnitOfWork.SaveChangesAsync(cancellationToken);

        // El contrato no pide pago ni entrega al aceptar: se elige una opción que el vendedor acepta.
        var (metodo, entrega) = ReglasCheckout.OpcionPorDefecto(publicacion.MetodosPago, publicacion.TiposEntrega);
        var punto = entrega == TiposEntregaPublicacion.EnPersona ? PuntoEncuentroPorAcordar : null;

        await _crearPedido.EjecutarDesdeOfertaAsync(
            negociacion.Conversacion.CompradorId,
            new CrearPedidoRequest(publicacion.Id, metodo, entrega, punto),
            new OfertaAceptada(actual.Id, actual.Monto),
            cancellationToken);

        return new RespuestaAplicada(negociacion, actual, TextosOfertaChat.Acepto(actual.Monto));
    }
}
