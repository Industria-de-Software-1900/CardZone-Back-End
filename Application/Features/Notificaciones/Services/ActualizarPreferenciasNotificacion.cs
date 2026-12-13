using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Rules;
using FluentValidation;

namespace Application.Features.Notificaciones.Services;

/// <summary>
/// HU-14.1: guarda los canales de los tipos enviados (los no enviados no cambian). EP-14: intentar
/// desactivar un aviso de pagos o seguridad se rechaza sin guardar nada.
/// </summary>
public class ActualizarPreferenciasNotificacion : IActualizarPreferenciasNotificacion
{
    private readonly IValidator<ActualizarPreferenciasRequest> _validator;
    private readonly IPreferenciaNotificacionWriteRepository _writeRepository;
    private readonly IObtenerPreferenciasNotificacion _obtenerPreferencias;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public ActualizarPreferenciasNotificacion(
        IValidator<ActualizarPreferenciasRequest> validator,
        IPreferenciaNotificacionWriteRepository writeRepository,
        IObtenerPreferenciasNotificacion obtenerPreferencias,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork)
    {
        _validator = validator;
        _writeRepository = writeRepository;
        _obtenerPreferencias = obtenerPreferencias;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PreferenciaNotificacionDto>> EjecutarAsync(
        ActualizarPreferenciasRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var cambios = request.Preferencias!
            .SelectMany(p => new[]
            {
                (p.Tipo, Canal: CanalesNotificacion.App, Activa: p.App),
                (p.Tipo, Canal: CanalesNotificacion.Correo, Activa: p.Correo),
                (p.Tipo, Canal: CanalesNotificacion.Push, Activa: p.Push)
            })
            .ToList();

        // Primero se valida todo: o se guardan todos los cambios o ninguno.
        foreach (var cambio in cambios.Where(c => !c.Activa))
            CatalogoNotificaciones.ValidarDesactivable(cambio.Tipo, cambio.Canal);

        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var existentes = (await _writeRepository.ObtenerDelUsuarioAsync(usuarioId, cancellationToken))
            .ToDictionary(p => (p.Tipo, p.Canal));

        foreach (var (tipo, canal, activa) in cambios.Where(c => !CatalogoNotificaciones.EsObligatoria(c.Tipo)))
        {
            if (existentes.TryGetValue((tipo, canal), out var preferencia))
                preferencia.CambiarActiva(activa);
            else if (!activa)
                _writeRepository.Agregar(PreferenciaNotificacion.Crear(usuarioId, tipo, canal, activa: false));
            // Sin fila y activa: ya es el valor por defecto, no hace falta guardarla.
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await _obtenerPreferencias.EjecutarAsync(cancellationToken);
    }
}
