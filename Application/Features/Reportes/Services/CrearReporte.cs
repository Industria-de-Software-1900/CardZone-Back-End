using Application.Common.Interfaces;
using Application.Features.Reportes.DTOs;
using Application.Features.Reportes.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Reportes.Services;

/// <summary>
/// HU-08.2: registra un reporte Pendiente contra un usuario o una publicación.
/// 400 si es contra uno mismo, 404 si el objetivo no existe, 409 si ya hay un reporte abierto del autor contra ese objetivo.
/// </summary>
public class CrearReporte : ICrearReporte
{
    private readonly IValidator<CrearReporteRequest> _validator;
    private readonly IReporteRepository _repository;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CrearReporte(
        IValidator<CrearReporteRequest> validator,
        IReporteRepository repository,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _validator = validator;
        _repository = repository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<ReporteCreadoDto> EjecutarAsync(CrearReporteRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var autorId = _currentUser.ObtenerUsuarioIdObligatorio();

        // "usuario" y "Usuario" son lo mismo: se normaliza al valor que guarda la base.
        var tipo = Canonico(TiposObjetivoReporte.Todos, request.TipoObjetivo);
        var motivo = Canonico(MotivosReporte.Todos, request.Motivo);

        // Una publicación reportada se atribuye a su vendedor; un usuario reportado, a sí mismo.
        var duenoId = tipo == TiposObjetivoReporte.Publicacion
            ? await _repository.ObtenerVendedorPublicacionVigenteAsync(request.ObjetivoId, cancellationToken)
                ?? throw new NotFoundException("La publicación no existe.")
            : request.ObjetivoId;

        // Lanza 400 si es un reporte a uno mismo (antes de gastar una consulta en comprobar que el usuario existe).
        var reporte = Reporte.Crear(
            autorId, tipo, request.ObjetivoId, duenoId, motivo, request.Comentario, _timeProvider.GetUtcNow());

        if (tipo == TiposObjetivoReporte.Usuario
            && !await _repository.UsuarioExisteAsync(request.ObjetivoId, cancellationToken))
        {
            throw new NotFoundException("El usuario no existe.");
        }

        if (await _repository.ExisteAbiertoAsync(autorId, tipo, request.ObjetivoId, cancellationToken))
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.ReporteAbierto,
                "Ya tienes un reporte pendiente contra este objetivo. Espera a que moderación lo revise.");
        }

        _repository.Agregar(reporte);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ReporteCreadoDto(
            reporte.Id, reporte.TipoObjetivo, reporte.ObjetivoId, reporte.Motivo,
            reporte.Comentario, reporte.Estado, reporte.CreadoEn);
    }

    private static string Canonico(IReadOnlyList<string> valores, string recibido) =>
        valores.First(v => string.Equals(v, recibido, StringComparison.OrdinalIgnoreCase));
}
