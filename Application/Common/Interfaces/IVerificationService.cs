using System;

namespace Application.Common.Interfaces;

public interface IVerificationService
{
    Task GenerarYEnviarCodigoCorreoAsync(Guid usuarioId, string correo, CancellationToken cancellationToken = default);
}
