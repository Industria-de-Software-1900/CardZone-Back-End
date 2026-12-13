using Application.Common.Interfaces;
using Application.Features.Verificacion.Interfaces;
using Core.Entities;
using Microsoft.Extensions.Logging;

namespace Application.Features.Verificacion.Services;

/// <summary>
/// HU-01.1: código de verificación de correo al registrarse. Usa el mismo hasher, vigencia (10 min) y
/// estrategia de envío que el reenvío (VerificarContacto), así el código se puede confirmar con el mismo flujo.
/// </summary>
public class EnviarCodigoRegistro : IVerificationService
{
    private const string Canal = "Correo";

    private readonly IVerificacionContactoRepository _repository;
    private readonly IHasherCodigoVerificacion _hasher;
    private readonly IEstrategiaEnvioVerificacion _envioCorreo;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EnviarCodigoRegistro> _logger;

    public EnviarCodigoRegistro(
        IVerificacionContactoRepository repository,
        IHasherCodigoVerificacion hasher,
        IEnumerable<IEstrategiaEnvioVerificacion> estrategias,
        TimeProvider timeProvider,
        ILogger<EnviarCodigoRegistro> logger)
    {
        _repository = repository;
        _hasher = hasher;
        _envioCorreo = estrategias.Single(e => string.Equals(e.CanalCanonico, Canal, StringComparison.OrdinalIgnoreCase));
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task GenerarYEnviarCodigoCorreoAsync(
        Guid usuarioId,
        string correo,
        CancellationToken cancellationToken = default)
    {
        var ahora = _timeProvider.GetUtcNow();
        var codigoPlano = _hasher.GenerarCodigoSeisDigitos();
        var codigo = CodigoVerificacion.CrearParaCorreo(
            usuarioId, _hasher.Hashear(codigoPlano), ahora, VerificarContacto.MinutosExpiracion);

        await _repository.GuardarNuevoCodigoAsync(codigo, ahora, cancellationToken);

        // Si el correo falla, el registro sigue: el usuario pide otro código con POST /verificacion/correo/enviar.
        try
        {
            await _envioCorreo.EnviarAsync(correo, codigoPlano, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "No se pudo enviar el código de verificación de registro al usuario {UsuarioId}.", usuarioId);
        }
    }
}
