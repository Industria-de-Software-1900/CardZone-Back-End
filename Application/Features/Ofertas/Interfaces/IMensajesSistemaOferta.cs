using Core.Entities;

namespace Application.Features.Ofertas.Interfaces;

/// <summary>
/// Mensajes de sistema de las ofertas en el chat ("Ofreció L 900.00"…): se guardan con la acción (mismo SaveChanges)
/// y se difunden después del commit con su ofertaId (que no se guarda: la tabla mensaje no tiene esa columna).
/// </summary>
public interface IMensajesSistemaOferta
{
    Mensaje Agregar(Conversacion conversacion, Guid autorId, string texto, DateTimeOffset ahora);

    Task DifundirAsync(Conversacion conversacion, Mensaje mensaje, Guid ofertaId);
}
