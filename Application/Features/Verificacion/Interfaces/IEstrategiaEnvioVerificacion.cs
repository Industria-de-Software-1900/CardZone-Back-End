using System;

namespace Application.Features.Verificacion.Interfaces;

public interface IEstrategiaEnvioVerificacion
{
    /// <summary>
    /// Valor canónico almacenado en BD: "Correo" o "Telefono".
    /// </summary>
    string CanalCanonico { get; }

    Task EnviarAsync(string destino, string codigoSeisDigitos, CancellationToken cancellationToken = default);
}
