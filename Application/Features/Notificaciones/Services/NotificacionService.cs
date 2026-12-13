using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Entities;
using Core.Rules;
using Microsoft.Extensions.Logging;

namespace Application.Features.Notificaciones.Services;

/// <summary>
/// HU-14.1: guarda la notificación (siempre) y la entrega por cada canal activo. Un canal que falla
/// se registra y no impide los demás: la notificación ya quedó guardada y visible en la app.
/// </summary>
public class NotificacionService : INotificacionService
{
    private readonly INotificacionWriteRepository _writeRepository;
    private readonly INotificacionReadRepository _readRepository;
    private readonly IPreferenciaNotificacionReadRepository _preferencias;
    private readonly IEnumerable<IEnviadorNotificacion> _enviadores;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<NotificacionService> _logger;

    public NotificacionService(
        INotificacionWriteRepository writeRepository,
        INotificacionReadRepository readRepository,
        IPreferenciaNotificacionReadRepository preferencias,
        IEnumerable<IEnviadorNotificacion> enviadores,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<NotificacionService> logger)
    {
        _writeRepository = writeRepository;
        _readRepository = readRepository;
        _preferencias = preferencias;
        _enviadores = enviadores;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task NotificarAsync(SolicitudNotificacion solicitud, CancellationToken cancellationToken = default)
    {
        var notificacion = Notificacion.Crear(
            solicitud.UsuarioId, solicitud.Tipo, solicitud.Titulo, solicitud.Texto, solicitud.Enlace,
            _timeProvider.GetUtcNow());

        _writeRepository.Agregar(notificacion);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var enviadores = await EnviadoresActivosAsync(solicitud, cancellationToken);
        if (enviadores.Count == 0)
            return;

        var destinatario = await _readRepository.ObtenerDestinatarioAsync(solicitud.UsuarioId, cancellationToken);
        if (destinatario is null)
            return; // Usuario inexistente: queda solo el registro.

        foreach (var enviador in enviadores)
        {
            try
            {
                await enviador.EnviarAsync(notificacion, destinatario, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "No se pudo enviar la notificación {NotificacionId} ({Tipo}) por {Canal}.",
                    notificacion.Id, notificacion.Tipo, enviador.Canal);
            }
        }
    }

    private async Task<List<IEnviadorNotificacion>> EnviadoresActivosAsync(
        SolicitudNotificacion solicitud,
        CancellationToken cancellationToken)
    {
        if (CatalogoNotificaciones.EsObligatoria(solicitud.Tipo))
            return _enviadores.ToList();

        var desactivados = await _preferencias.ListarCanalesDesactivadosAsync(
            solicitud.UsuarioId, solicitud.Tipo, cancellationToken);
        return _enviadores.Where(e => !desactivados.Contains(e.Canal)).ToList();
    }
}
