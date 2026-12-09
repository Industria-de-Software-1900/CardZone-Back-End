using Application.Features.Usuarios.DTOs;

namespace Application.Features.Usuarios.Interfaces;

public interface IObtenerMiCuenta
{
    Task<MiCuentaResponse> EjecutarAsync(CancellationToken cancellationToken = default);
}
