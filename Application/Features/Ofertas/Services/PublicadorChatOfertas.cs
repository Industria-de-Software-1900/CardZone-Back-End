using Application.Common.Interfaces;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Core.Entities;

namespace Application.Features.Ofertas.Services;

/// <summary>
/// HU-07.2 + HU-07.1: guarda el mensaje de sistema de la oferta en el chat y lo emite por el hub con su ofertaId.
/// No publica MensajeEnviado: el aviso de la oferta ya es el cambio de estado, no un mensaje nuevo.
/// Se llama después de confirmar la oferta; si falla, OperadorNegociacion lo registra sin deshacer la oferta.
/// </summary>
public class PublicadorChatOfertas : IPublicadorChatOfertas
{
    private readonly IConversacionRepository _conversaciones;
    private readonly IMensajeRepository _mensajes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDifusorMensajesChat _difusor;

    public PublicadorChatOfertas(
        IConversacionRepository conversaciones,
        IMensajeRepository mensajes,
        IUnitOfWork unitOfWork,
        IDifusorMensajesChat difusor)
    {
        _conversaciones = conversaciones;
        _mensajes = mensajes;
        _unitOfWork = unitOfWork;
        _difusor = difusor;
    }

    public async Task PublicarAsync(MensajeOfertaChat mensaje, CancellationToken cancellationToken = default)
    {
        var conversacion = await _conversaciones.ObtenerAsync(mensaje.ConversacionId, cancellationToken);
        if (conversacion is null)
            return;

        var registro = Mensaje.CrearTexto(conversacion.Id, mensaje.AutorId, mensaje.Texto, mensaje.EnviadoEn);
        _mensajes.Agregar(registro);
        conversacion.RegistrarMensaje(registro.EnviadoEn);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new MensajeDto(
            registro.Id, registro.ConversacionId, registro.AutorId, registro.Texto, registro.FotoUrl, mensaje.OfertaId,
            registro.EnviadoEn, registro.MarcadoRiesgo);
        await _difusor.DifundirAsync([conversacion.CompradorId, conversacion.VendedorId], dto, CancellationToken.None);
    }
}
