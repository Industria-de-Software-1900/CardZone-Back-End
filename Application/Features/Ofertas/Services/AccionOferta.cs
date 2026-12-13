using Core.Entities;
using Core.Rules;

namespace Application.Features.Ofertas.Services;

/// <summary>Strategy: lo que cada respuesta (aceptar, rechazar, contraofertar) hace sobre la negociación bloqueada.</summary>
public delegate ResultadoAccionOferta AccionOferta(ContextoAccionOferta contexto);

public record ContextoAccionOferta(
    NegociacionOferta Negociacion,
    Conversacion Conversacion,
    Publicacion Publicacion,
    Guid UsuarioId,
    DateTimeOffset Ahora);

/// <param name="TextoSistema">Mensaje de sistema para el chat; null si no hubo cambios.</param>
/// <param name="NuevaRonda">Fila nueva (contraoferta) o null.</param>
/// <param name="AccionEvento">Acción de OfertaActualizada; null si no hay que avisar.</param>
public record ResultadoAccionOferta(string? TextoSistema, Oferta? NuevaRonda, string? AccionEvento, decimal Monto)
{
    /// <summary>Repetir una acción ya aplicada (p. ej. aceptar dos veces): no se guarda ni se avisa nada.</summary>
    public static readonly ResultadoAccionOferta SinCambios = new(null, null, null, 0);
}
