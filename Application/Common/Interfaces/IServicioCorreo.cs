using System;

namespace Application.Common.Interfaces;

public interface IServicioCorreo
{
    Task EnviarRecuperacionContrasenaAsync(
        string correoDestino,
        string nombreUsuario, 
        string enlaceRestablecimiento,
        CancellationToken cancellationToken = default);
}
