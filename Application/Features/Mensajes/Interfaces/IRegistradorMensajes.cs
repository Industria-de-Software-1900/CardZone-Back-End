using Application.Features.Mensajes.DTOs;
using Core.Entities;

namespace Application.Features.Mensajes.Interfaces;

/// <summary>Paso común de los envíos: guarda, actualiza la conversación, difunde y publica el evento.</summary>
public interface IRegistradorMensajes
{
    Task<MensajeDto> RegistrarAsync(Conversacion conversacion, Mensaje mensaje, CancellationToken cancellationToken = default);
}
