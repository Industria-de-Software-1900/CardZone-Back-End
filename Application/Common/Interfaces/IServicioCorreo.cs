using System;

namespace Application.Common.Interfaces;

public interface IServicioCorreo
{
    Task EnviarRecuperacionContrasenaAsync(
        string correoDestino,
        string nombreUsuario, 
        string enlaceRestablecimiento,
        CancellationToken cancellationToken = default);
    Task EnviarCorreoAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken cancellationToken = default);
}
