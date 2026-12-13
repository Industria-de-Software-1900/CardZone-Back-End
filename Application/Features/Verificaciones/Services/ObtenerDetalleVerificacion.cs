using Application.Common.Interfaces;
using Application.Features.Verificaciones.DTOs;
using Application.Features.Verificaciones.Interfaces;
using Core.Exceptions;

namespace Application.Features.Verificaciones.Services;

/// <summary>
/// HU-04.2: el verificador abre la solicitud. La toma (EnRevision, asignada a él) para que otro no la revise a la vez.
/// </summary>
public class ObtenerDetalleVerificacion : IObtenerDetalleVerificacion
{
    private readonly ISolicitudVerificacionRepository _solicitudes;
    private readonly IVerificacionesReadRepository _lectura;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public ObtenerDetalleVerificacion(
        ISolicitudVerificacionRepository solicitudes,
        IVerificacionesReadRepository lectura,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork)
    {
        _solicitudes = solicitudes;
        _lectura = lectura;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<DetalleVerificacionDto> EjecutarAsync(Guid solicitudId, CancellationToken cancellationToken = default)
    {
        var verificadorId = _currentUser.ObtenerUsuarioIdObligatorio();
        var solicitud = await _solicitudes.ObtenerAsync(solicitudId, cancellationToken)
            ?? throw NoEncontrada(solicitudId);

        solicitud.TomarEnRevision(verificadorId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await _lectura.ObtenerDetalleAsync(solicitudId, cancellationToken)
            ?? throw NoEncontrada(solicitudId);
    }

    private static NotFoundException NoEncontrada(Guid id) =>
        new($"No se encontró la solicitud de verificación '{id}'.");
}
