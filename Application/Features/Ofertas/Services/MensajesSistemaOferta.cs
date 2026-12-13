using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Ofertas.Interfaces;
using Core.Entities;
using Microsoft.Extensions.Logging;

namespace Application.Features.Ofertas.Services;

public class MensajesSistemaOferta : IMensajesSistemaOferta
{
    private readonly IMensajeRepository _mensajes;
    private readonly IDifusorMensajesChat _difusor;
    private readonly ILogger<MensajesSistemaOferta> _logger;

    public MensajesSistemaOferta(
        IMensajeRepository mensajes,
        IDifusorMensajesChat difusor,
        ILogger<MensajesSistemaOferta> logger)
    {
        _mensajes = mensajes;
        _difusor = difusor;
        _logger = logger;
    }

    public Mensaje Agregar(Conversacion conversacion, Guid autorId, string texto, DateTimeOffset ahora)
    {
        var mensaje = Mensaje.CrearTexto(conversacion.Id, autorId, texto, ahora);
        _mensajes.Agregar(mensaje);
        conversacion.RegistrarMensaje(ahora);
        return mensaje;
    }

    public async Task DifundirAsync(Conversacion conversacion, Mensaje mensaje, Guid ofertaId)
    {
        var dto = new MensajeDto(
            mensaje.Id, mensaje.ConversacionId, mensaje.AutorId, mensaje.Texto, mensaje.FotoUrl, ofertaId,
            mensaje.EnviadoEn, mensaje.MarcadoRiesgo);

        try
        {
            await _difusor.DifundirAsync([conversacion.CompradorId, conversacion.VendedorId], dto, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo entregar en vivo el mensaje de oferta {MensajeId}.", mensaje.Id);
        }
    }
}
