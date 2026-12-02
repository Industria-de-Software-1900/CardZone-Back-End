using System;
using Application.Common.Interfaces;
using Application.Features.Verificacion.Interfaces;

namespace Application.Features.Verificacion.Services;

public class EstrategiaEnvioTelefono : IEstrategiaEnvioVerificacion
{
    private readonly IServicioSms _servicioSms;

    public EstrategiaEnvioTelefono(IServicioSms servicioSms)
    {
        _servicioSms = servicioSms;
    }

    public string CanalCanonico => "Telefono";

    public async Task EnviarAsync(string destino, string codigoSeisDigitos, CancellationToken cancellationToken = default)
    {
        var mensaje = $"CardZone: Tu codigo de verificacion es {codigoSeisDigitos}. Valido por 10 minutos.";
        await _servicioSms.EnviarSmsAsync(destino, mensaje, cancellationToken);
    }
}
