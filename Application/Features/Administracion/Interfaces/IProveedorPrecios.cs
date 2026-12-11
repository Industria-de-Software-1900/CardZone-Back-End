using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

/// <summary>
/// HU-15.5: única fuente de precios para los servicios (destacados, suscripciones).
/// Los montos salen de la base, nunca de constantes (criterio de EP-15).
/// </summary>
public interface IProveedorPrecios
{
    /// <summary>Precio vigente de la clave; NotFoundException si no tiene uno vigente.</summary>
    Task<PrecioVigente> ObtenerPrecioVigenteAsync(string clave, CancellationToken cancellationToken = default);
}
