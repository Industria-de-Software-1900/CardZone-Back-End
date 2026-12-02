using System;
using Application.Features.Verificacion.DTOs;

namespace Application.Features.Verificacion.Interfaces;

public interface IVerificarContacto
{
    Task<EstadoVerificacionResponse> ObtenerEstadoAsync(
        CancellationToken cancellationToken = default);

    Task<EnviarCodigoVerificacionResponse> EnviarCodigoAsync(
        string canalRuta,
        EnviarCodigoVerificacionRequest? request,
        CancellationToken cancellationToken = default);

    Task<ConfirmarCodigoVerificacionResponse> ConfirmarCodigoAsync(
        string canalRuta,
        ConfirmarCodigoVerificacionRequest request,
        CancellationToken cancellationToken = default);
}
