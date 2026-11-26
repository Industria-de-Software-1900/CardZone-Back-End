using System;

namespace Application.Common.Interfaces;

public interface IServicioCorreo
{
    Task EnviarRecuperacionCOntrasenaAsync(
        string asunto,
        string correoDestino,
        string nombreUsuario, 
        string enlaceRestablecimiento,
         CancellationToken cancellationToken = default);
}
