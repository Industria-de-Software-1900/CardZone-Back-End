using System;
using Application.Common.Interfaces;
using Application.Features.Verificacion.Interfaces;

namespace Application.Features.Verificacion.Services;

public class EstrategiaEnvioCorreo : IEstrategiaEnvioVerificacion
{
    private readonly IServicioCorreo _servicioCorreo;

    public EstrategiaEnvioCorreo(IServicioCorreo servicioCorreo)
    {
        _servicioCorreo = servicioCorreo;
    }

    public string CanalCanonico => "Correo";

    public async Task EnviarAsync(string destino, string codigoSeisDigitos, CancellationToken cancellationToken = default)
    {
        var asunto = "Tu código de verificación de CardZone";
        var cuerpo = $"""
            <h2>Verifica tu correo en CardZone</h2>
            <p>Tu código de verificación es: <strong>{codigoSeisDigitos}</strong></p>
            <p>Este código vence en <strong>10 minutos</strong>. No lo compartas con nadie.</p>
            """;

        await _servicioCorreo.EnviarCorreoAsync(destino, asunto, cuerpo, cancellationToken);
    }
}
