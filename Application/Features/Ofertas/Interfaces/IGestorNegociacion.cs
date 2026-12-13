using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Services;

namespace Application.Features.Ofertas.Interfaces;

/// <summary>
/// Paso común de aceptar, rechazar y contraofertar: bloquea la conversación, comprueba participante y vencimiento,
/// aplica la acción, guarda el mensaje de sistema y, después del commit, lo difunde y publica el evento.
/// </summary>
public interface IGestorNegociacion
{
    Task<OfertaDto> ResponderAsync(Guid ofertaId, AccionOferta accion, CancellationToken cancellationToken = default);
}
