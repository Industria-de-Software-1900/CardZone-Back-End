using Application.Common.Interfaces;
using Application.Features.Catalogos.Interfaces;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Verificaciones.DTOs;
using Application.Features.Verificaciones.Interfaces;
using Core.Entities;
using Core.Enums;
using Core.Events;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Verificaciones.Services;

/// <summary>
/// HU-04.2: el verificador registra el resultado. Auténtico → la publicación queda con su condición verificada;
/// no auténtico → se rechaza con el motivo (se guarda la condición declarada porque la columna es obligatoria).
/// La solicitud queda Resuelta y se avisa al vendedor.
/// </summary>
public class RegistrarReporteVerificacion : IRegistrarReporteVerificacion
{
    private readonly ISolicitudVerificacionRepository _solicitudes;
    private readonly IReporteVerificacionRepository _reportes;
    private readonly IPublicacionWriteRepository _publicaciones;
    private readonly ICatalogosPublicacionReadRepository _catalogos;
    private readonly IValidator<RegistrarReporteRequest> _validator;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly IPublicadorEventos _eventos;

    public RegistrarReporteVerificacion(
        ISolicitudVerificacionRepository solicitudes,
        IReporteVerificacionRepository reportes,
        IPublicacionWriteRepository publicaciones,
        ICatalogosPublicacionReadRepository catalogos,
        IValidator<RegistrarReporteRequest> validator,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        IPublicadorEventos eventos)
    {
        _solicitudes = solicitudes;
        _reportes = reportes;
        _publicaciones = publicaciones;
        _catalogos = catalogos;
        _validator = validator;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _eventos = eventos;
    }

    public async Task EjecutarAsync(
        Guid solicitudId,
        RegistrarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var verificadorId = _currentUser.ObtenerUsuarioIdObligatorio();

        var solicitud = await _solicitudes.ObtenerAsync(solicitudId, cancellationToken)
            ?? throw new NotFoundException($"No se encontró la solicitud de verificación '{solicitudId}'.");
        var publicacion = await _publicaciones.ObtenerConDetalleAsync(solicitud.PublicacionId, cancellationToken)
            ?? throw new NotFoundException($"No se encontró la publicación '{solicitud.PublicacionId}'.");

        var ahora = _timeProvider.GetUtcNow();
        solicitud.Resolver(verificadorId, ahora);

        string condicionAsignada;
        if (request.Autentico)
        {
            condicionAsignada = await CondicionDeLaGuiaAsync(
                publicacion.TipoCondicion, request.CondicionVerificada ?? string.Empty, cancellationToken);
            publicacion.AsignarCondicionVerificada(condicionAsignada, ahora);
        }
        else
        {
            condicionAsignada = publicacion.CondicionDeclarada;
        }

        var reporte = ReporteVerificacion.Crear(
            solicitud.Id,
            verificadorId,
            condicionAsignada,
            request.Autentico ? Autenticidad.Autentico : Autenticidad.Falso,
            request.Observaciones,
            ahora);
        _reportes.Agregar(reporte);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _eventos.PublicarAsync(new VerificacionResuelta(
            publicacion.Id,
            publicacion.VendedorId,
            publicacion.Titulo,
            request.Autentico,
            request.Autentico ? null : reporte.Notas,
            ahora), cancellationToken);
    }

    /// <summary>EP-04: la condición debe ser un código de la guía del tipo de la publicación.</summary>
    private async Task<string> CondicionDeLaGuiaAsync(string tipo, string solicitada, CancellationToken cancellationToken)
    {
        var guia = await _catalogos.ObtenerGuiaCondicionesAsync(cancellationToken);
        return guia.FirstOrDefault(c =>
                   string.Equals(c.Tipo, tipo, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(c.Codigo, solicitada.Trim(), StringComparison.OrdinalIgnoreCase))?.Codigo
               ?? throw new DomainException($"La condición '{solicitada}' no existe para el tipo {tipo}.");
    }
}
