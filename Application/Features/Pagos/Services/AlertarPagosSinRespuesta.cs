using Application.Common.Interfaces;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Pagos.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Rules;

namespace Application.Features.Pagos.Services;

/// <summary>
/// HU-10.1: si el vendedor no responde un comprobante en 48 h, se notifica a cada moderador.
/// La lectura excluye los comprobantes ya alertados, así que repetir la ejecución no duplica alertas.
/// </summary>
public class AlertarPagosSinRespuesta : IAlertarPagosSinRespuesta
{
    public const string Titulo = "Pago sin respuesta del vendedor";

    private readonly IPagosSinRespuestaReadRepository _readRepository;
    private readonly INotificacionWriteRepository _notificaciones;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public AlertarPagosSinRespuesta(
        IPagosSinRespuestaReadRepository readRepository,
        INotificacionWriteRepository notificaciones,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _readRepository = readRepository;
        _notificaciones = notificaciones;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<int> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var ahora = _timeProvider.GetUtcNow();
        var vencidos = await _readRepository.ListarAsync(PlazoConfirmacionPago.LimiteVencidos(ahora), cancellationToken);
        if (vencidos.Count == 0)
            return 0;

        var moderadores = await _readRepository.ListarModeradoresAsync(cancellationToken);
        if (moderadores.Count == 0)
            return 0; // Sin moderadores no hay a quién avisar; se reintenta en la siguiente ejecución.

        foreach (var pago in vencidos)
        {
            var texto = $"El vendedor no confirmó ni rechazó en {PlazoConfirmacionPago.Plazo.TotalHours:0} horas " +
                        $"el comprobante del pedido {pago.PedidoId} (subido el {pago.SubidoEn.ToUniversalTime():yyyy-MM-dd HH:mm} UTC).";

            foreach (var moderadorId in moderadores)
            {
                _notificaciones.Agregar(Notificacion.Crear(
                    moderadorId, TiposNotificacion.PagoSinRespuesta, Titulo, texto, EnlacePedido(pago.PedidoId), ahora));
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return vencidos.Count;
    }

    public const string PrefijoEnlacePedido = "/pedidos/";

    /// <summary>Enlace de la alerta; también sirve para saber qué pedidos ya se alertaron.</summary>
    public static string EnlacePedido(Guid pedidoId) => PrefijoEnlacePedido + pedidoId;
}
