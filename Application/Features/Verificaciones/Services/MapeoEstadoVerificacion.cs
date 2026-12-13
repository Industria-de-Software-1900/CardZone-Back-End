using Application.Features.Verificaciones.DTOs;
using Core.Enums;

namespace Application.Features.Verificaciones.Services;

/// <summary>Traduce la solicitud y su reporte al estado que ve el vendedor; null si no hay verificación vigente.</summary>
public static class MapeoEstadoVerificacion
{
    public static EstadoVerificacionDto? Desde(
        EstadoSolicitudVerificacion estado,
        Autenticidad? autenticidad,
        string? notas) => estado switch
    {
        EstadoSolicitudVerificacion.Pendiente or EstadoSolicitudVerificacion.EnRevision =>
            new EstadoVerificacionDto(EstadosVerificacionArticulo.Pendiente, null),
        EstadoSolicitudVerificacion.Resuelta when autenticidad == Autenticidad.Autentico =>
            new EstadoVerificacionDto(EstadosVerificacionArticulo.Verificada, null),
        EstadoSolicitudVerificacion.Resuelta =>
            new EstadoVerificacionDto(EstadosVerificacionArticulo.Rechazada, notas),
        _ => null
    };
}
