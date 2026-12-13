using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;

namespace Application.Features.Ofertas.Services;

internal static class LectorOfertas
{
    public static async Task<OfertaDto> ObtenerAsync(
        IOfertasReadRepository lectura, Guid conversacionId, Guid ofertaId, DateTimeOffset ahora, CancellationToken cancellationToken)
    {
        var contexto = await lectura.ObtenerContextoAsync(conversacionId, cancellationToken)
            ?? throw GestorNegociacion.OfertaNoEncontrada(ofertaId);
        var negociacion = MapeoOferta.Negociaciones(contexto).FirstOrDefault(n => n.Contiene(ofertaId))
            ?? throw GestorNegociacion.OfertaNoEncontrada(ofertaId);
        return MapeoOferta.ADto(negociacion, contexto, ahora);
    }
}
