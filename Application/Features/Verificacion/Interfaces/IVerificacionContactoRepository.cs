using System;
using Application.Features.Verificacion.DTOs;
using Core.Entities;
using Microsoft.Extensions.Options;




namespace Application.Features.Verificacion.Interfaces;

public interface IVerificacionContactoRepository
{
    Task<EstadoContactoUsuario?> ObtenerEstadoContactoAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    Task<(bool Exitoso, string? Error)> ActualizarTelefonoPendienteAsync(
        Guid usuarioId,
        string telefonoNormalizado,
        CancellationToken cancellationToken = default);

    Task<CodigoVerificacion?> ObtenerUltimoCodigoAsync(
        Guid usuarioId,
        string canalCanonico,
        CancellationToken cancellationToken = default);

    Task GuardarNuevoCodigoAsync(
        CodigoVerificacion nuevoCodigo,
        DateTimeOffset ahora,
        CancellationToken cancellationToken = default);

    Task IncrementarIntentoFallidoAsync(
        CodigoVerificacion codigo,
        CancellationToken cancellationToken = default);

    Task ConfirmarCanalAsync(
        CodigoVerificacion codigo,
        DateTimeOffset ahora,
        CancellationToken cancellationToken = default);
}
