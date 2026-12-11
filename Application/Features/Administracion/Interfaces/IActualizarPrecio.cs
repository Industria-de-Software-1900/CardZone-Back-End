using Application.Features.Administracion.DTOs;
using CardZone.Contracts.Administracion;

namespace Application.Features.Administracion.Interfaces;

public interface IActualizarPrecio
{
    Task<PrecioActualizadoResponse> EjecutarAsync(
        string clave, ActualizarPrecioRequest request, CancellationToken cancellationToken = default);
}
