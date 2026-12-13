using Application.Common.Interfaces;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Verificaciones.DTOs;
using Application.Features.Verificaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;

namespace Application.Features.Verificaciones.Services;

/// <summary>
/// HU-04.2: el vendedor pide verificar su publicación activa. Solo una solicitud abierta a la vez;
/// se puede volver a pedir si la anterior fue rechazada.
/// </summary>
public class SolicitarVerificacion : ISolicitarVerificacion
{
    private readonly IObtenedorPublicacionPropia _obtenedor;
    private readonly ISolicitudVerificacionRepository _solicitudes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public SolicitarVerificacion(
        IObtenedorPublicacionPropia obtenedor,
        ISolicitudVerificacionRepository solicitudes,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _obtenedor = obtenedor;
        _solicitudes = solicitudes;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<EstadoVerificacionDto> EjecutarAsync(Guid publicacionId, CancellationToken cancellationToken = default)
    {
        var publicacion = await _obtenedor.ObtenerAsync(publicacionId, cancellationToken);

        if (publicacion.Estado != EstadosPublicacion.Activa)
            throw Conflicto("Solo se puede verificar una publicación activa.");

        if (publicacion.CondicionVerificada is not null)
            throw Conflicto("Esta publicación ya está verificada.");

        if (await _solicitudes.ExisteAbiertaAsync(publicacion.Id, cancellationToken))
            throw Conflicto("La verificación ya está en curso.");

        _solicitudes.Agregar(SolicitudVerificacion.Crear(
            publicacion.Id, publicacion.VendedorId, _timeProvider.GetUtcNow()));
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new EstadoVerificacionDto(EstadosVerificacionArticulo.Pendiente, null);
    }

    private static ConflictoEstadoException Conflicto(string mensaje) =>
        new(ConflictoEstadoException.EstadoInvalido, mensaje);
}
