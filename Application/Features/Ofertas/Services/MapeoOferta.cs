using Application.Features.Ofertas.DTOs;
using Core.Constants;
using Core.Rules;

namespace Application.Features.Ofertas.Services;

public static class MapeoOferta
{
    public static IReadOnlyList<NegociacionOferta> Negociaciones(ContextoOfertas contexto) =>
        NegociacionOferta.Armar(contexto.Filas, contexto.CompradorId, contexto.VendedorId);

    public static OfertaDto ADto(NegociacionOferta negociacion, ContextoOfertas contexto, DateTimeOffset ahora)
    {
        var estado = negociacion.EstadoVisible(ahora);
        var abierta = estado is EstadosOferta.Pendiente or EstadosOferta.Contraofertada;
        var pedidoId = negociacion.Rondas
            .Select(r => contexto.PedidoPorOferta.TryGetValue(r.Id, out var id) ? id : (Guid?)null)
            .FirstOrDefault(id => id is not null);

        return new OfertaDto(
            negociacion.Raiz.Id,
            contexto.PublicacionId,
            contexto.ConversacionId,
            contexto.CompradorId,
            contexto.VendedorId,
            contexto.Precio,
            negociacion.Ultima.Monto,
            estado,
            negociacion.Rondas.Select(r => new RondaOfertaDto(r.AutorId, r.Monto, r.CreadaEn)).ToList(),
            abierta ? negociacion.VenceEn : null,
            estado == EstadosOferta.Aceptada ? pedidoId : null,
            negociacion.Raiz.CreadaEn,
            new PublicacionOfertaDto(contexto.Titulo, contexto.FotoUrl));
    }
}
