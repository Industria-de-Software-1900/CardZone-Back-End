using Application.Common.Interfaces;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Core.Entities;
using Core.Events;
using Microsoft.Extensions.Logging;

namespace Application.Features.Mensajes.Services;

/// <summary>
/// Guarda el mensaje junto con ultimo_mensaje_en (un solo SaveChanges), lo entrega en vivo a los dos participantes
/// y publica MensajeEnviado. Si la entrega en vivo falla, el mensaje ya quedó guardado: se registra y se sigue.
/// </summary>
public class RegistradorMensajes : IRegistradorMensajes
{
    private readonly IMensajeRepository _mensajes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDifusorMensajesChat _difusor;
    private readonly IPublicadorEventos _eventos;
    private readonly ILogger<RegistradorMensajes> _logger;

    public RegistradorMensajes(
        IMensajeRepository mensajes,
        IUnitOfWork unitOfWork,
        IDifusorMensajesChat difusor,
        IPublicadorEventos eventos,
        ILogger<RegistradorMensajes> logger)
    {
        _mensajes = mensajes;
        _unitOfWork = unitOfWork;
        _difusor = difusor;
        _eventos = eventos;
        _logger = logger;
    }

    public async Task<MensajeDto> RegistrarAsync(
        Conversacion conversacion,
        Mensaje mensaje,
        CancellationToken cancellationToken = default)
    {
        _mensajes.Agregar(mensaje);
        conversacion.RegistrarMensaje(mensaje.EnviadoEn);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new MensajeDto(
            mensaje.Id, mensaje.ConversacionId, mensaje.AutorId, mensaje.Texto, mensaje.FotoUrl, null, mensaje.EnviadoEn,
            mensaje.MarcadoRiesgo);

        // Ya guardado: la entrega y el aviso no se cancelan aunque el cliente se desconecte.
        try
        {
            await _difusor.DifundirAsync([conversacion.CompradorId, conversacion.VendedorId], dto, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo entregar en vivo el mensaje {MensajeId}.", mensaje.Id);
        }

        await _eventos.PublicarAsync(new MensajeEnviado(
            conversacion.Id,
            mensaje.Id,
            mensaje.AutorId,
            conversacion.OtroParticipante(mensaje.AutorId),
            mensaje.Texto,
            mensaje.EnviadoEn), CancellationToken.None);

        return dto;
    }
}
