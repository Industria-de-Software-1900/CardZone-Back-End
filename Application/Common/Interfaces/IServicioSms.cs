using System;

namespace Application.Common.Interfaces;

public interface IServicioSms
{
    Task EnviarSmsAsync(string numeroTelefono, string mensaje, CancellationToken cancellationToken =default);
}
