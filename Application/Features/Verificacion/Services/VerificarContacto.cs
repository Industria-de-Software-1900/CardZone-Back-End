using System;
using Application.Common.Interfaces;
using Application.Features.Verificacion.DTOs;
using Application.Features.Verificacion.Interfaces;
using Core.Entities;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Verificacion.Services;

public class VerificarContacto : IVerificarContacto
{
    public const int MinutosExpiracion = 10;
    public const int SegundosCooldownReenvio = 60;
    public const short MaximoIntentos = 5;

    private readonly ICurrentUserService _currentUser;
    private readonly IVerificacionContactoRepository _repository;
    private readonly IHasherCodigoVerificacion _hasher;
    private readonly IReadOnlyDictionary<string, IEstrategiaEnvioVerificacion> _estrategias;
    private readonly IValidator<ConfirmarCodigoVerificacionRequest> _confirmarValidator;
    private readonly TimeProvider _timeProvider;

    public VerificarContacto(
        ICurrentUserService currentUser,
        IVerificacionContactoRepository repository,
        IHasherCodigoVerificacion hasher,
        IEnumerable<IEstrategiaEnvioVerificacion> estrategias,
        IValidator<ConfirmarCodigoVerificacionRequest> confirmarValidator,
        TimeProvider? timeProvider = null)
    {
        _currentUser = currentUser;
        _repository = repository;
        _hasher = hasher;
        _estrategias = estrategias.ToDictionary(e => e.CanalCanonico, StringComparer.OrdinalIgnoreCase);
        _confirmarValidator = confirmarValidator;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<EstadoVerificacionResponse> ObtenerEstadoAsync(
        CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var estado = await _repository.ObtenerEstadoContactoAsync(usuarioId, cancellationToken)
            ?? throw new NotFoundException("No se encontró el usuario autenticado.");

        return new EstadoVerificacionResponse(
            EmailEnmascarado: EnmascararDestino("Correo", estado.Email),
            CorreoVerificado: estado.CorreoVerificado,
            TelefonoEnmascarado: estado.Telefono is not null ? EnmascararDestino("Telefono", estado.Telefono) : null,
            TelefonoVerificado: estado.TelefonoVerificado,
            PuedePublicarYComprar: estado.CorreoVerificado && estado.TelefonoVerificado);
    }

    public async Task<EnviarCodigoVerificacionResponse> EnviarCodigoAsync(
        string canalRuta,
        EnviarCodigoVerificacionRequest? request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var canalCanonico = NormalizarCanal(canalRuta);

        var estadoUsuario = await _repository.ObtenerEstadoContactoAsync(usuarioId, cancellationToken)
            ?? throw new NotFoundException("No se encontró el usuario autenticado.");

        string destino;

        if (canalCanonico == "Correo")
        {
            if (estadoUsuario.CorreoVerificado)
            {
                throw new DomainException("Tu correo electrónico ya se encuentra verificado.");
            }

            destino = estadoUsuario.Email;
        }
        else
        {
            if (estadoUsuario.TelefonoVerificado)
            {
                throw new DomainException("Tu número de teléfono ya se encuentra verificado.");
            }

            if (!string.IsNullOrWhiteSpace(request?.Telefono))
            {
                var telefonoLimpio = request.Telefono.Trim();
                var (actualizado, error) = await _repository.ActualizarTelefonoPendienteAsync(
                    usuarioId, telefonoLimpio, cancellationToken);

                if (!actualizado)
                {
                    throw new DomainException(error ?? "No se pudo registrar el número de teléfono.");
                }

                destino = telefonoLimpio;
            }
            else if (!string.IsNullOrWhiteSpace(estadoUsuario.Telefono))
            {
                destino = estadoUsuario.Telefono;
            }
            else
            {
                throw new DomainException("Debes indicar un número de teléfono antes de solicitar el código SMS.");
            }
        }

        var ahora = _timeProvider.GetUtcNow();
        var ultimoCodigo = await _repository.ObtenerUltimoCodigoAsync(usuarioId, canalCanonico, cancellationToken);

        if (ultimoCodigo is not null)
        {
            var transcurrido = ahora - ultimoCodigo.CreadoEn;
            if (transcurrido < TimeSpan.FromSeconds(SegundosCooldownReenvio))
            {
                var segundosRestantes = (int)Math.Ceiling(SegundosCooldownReenvio - transcurrido.TotalSeconds);
                throw new TooManyRequestsException(
                    $"Debes esperar {segundosRestantes} segundos antes de solicitar un nuevo código.",
                    segundosRestantes);
            }
        }

        var codigoPlano = _hasher.GenerarCodigoSeisDigitos();
        var hashCodigo = _hasher.Hashear(codigoPlano);

        var nuevoCodigo = canalCanonico == "Correo"
            ? CodigoVerificacion.CrearParaCorreo(usuarioId, hashCodigo, ahora, MinutosExpiracion)
            : CodigoVerificacion.CrearParaTelefono(usuarioId, hashCodigo, ahora, MinutosExpiracion);

        await _repository.GuardarNuevoCodigoAsync(nuevoCodigo, ahora, cancellationToken);

        var estrategia = _estrategias[canalCanonico];
        await estrategia.EnviarAsync(destino, codigoPlano, cancellationToken);

        return new EnviarCodigoVerificacionResponse(
            Canal: canalCanonico,
            DestinoEnmascarado: EnmascararDestino(canalCanonico, destino),
            ExpiraEn: nuevoCodigo.ExpiraEn,
            ReintentoDisponibleEnSegundos: SegundosCooldownReenvio);
    }

    public async Task<ConfirmarCodigoVerificacionResponse> ConfirmarCodigoAsync(
        string canalRuta,
        ConfirmarCodigoVerificacionRequest request,
        CancellationToken cancellationToken = default)
    {
        await _confirmarValidator.ValidateAndThrowAsync(request, cancellationToken);

        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var canalCanonico = NormalizarCanal(canalRuta);

        var estadoUsuario = await _repository.ObtenerEstadoContactoAsync(usuarioId, cancellationToken)
            ?? throw new NotFoundException("No se encontró el usuario autenticado.");

        if ((canalCanonico == "Correo" && estadoUsuario.CorreoVerificado)
            || (canalCanonico == "Telefono" && estadoUsuario.TelefonoVerificado))
        {
            return new ConfirmarCodigoVerificacionResponse(
                Canal: canalCanonico,
                Verificado: true,
                CorreoVerificado: estadoUsuario.CorreoVerificado,
                TelefonoVerificado: estadoUsuario.TelefonoVerificado,
                PuedePublicarYComprar: estadoUsuario.CorreoVerificado && estadoUsuario.TelefonoVerificado);
        }

        var codigoActivo = await _repository.ObtenerUltimoCodigoAsync(usuarioId, canalCanonico, cancellationToken);

        if (codigoActivo is null || codigoActivo.EstaUsado)
        {
            throw new DomainException("No hay un código de verificación pendiente. Solicita uno nuevo.");
        }

        if (codigoActivo.SuperoMaximoIntentos(MaximoIntentos))
        {
            throw new DomainException("Has alcanzado el máximo de 5 intentos permitidos. Solicita un nuevo código.");
        }

        var ahora = _timeProvider.GetUtcNow();
        if (codigoActivo.EstaExpirado(ahora))
        {
            throw new DomainException("El código de verificación ha expirado. Solicita uno nuevo.");
        
        }

        if (!_hasher.Verificar(request.Codigo, codigoActivo.CodigoHash))
        {
            await _repository.IncrementarIntentoFallidoAsync(codigoActivo, cancellationToken);

            var intentosRestantes = MaximoIntentos - codigoActivo.Intentos;
            if (intentosRestantes <= 0)
            {
                throw new DomainException("Código incorrecto. Has agotado los 5 intentos permitidos; solicita un nuevo código.");
            }

            throw new DomainException($"Código incorrecto. Te quedan {intentosRestantes} intento(s).");
        }

        await _repository.ConfirmarCanalAsync(codigoActivo, ahora, cancellationToken);

        var correoVerificado = estadoUsuario.CorreoVerificado || canalCanonico == "Correo";
        var telefonoVerificado = estadoUsuario.TelefonoVerificado || canalCanonico == "Telefono";

        return new ConfirmarCodigoVerificacionResponse(
            Canal: canalCanonico,
            Verificado: true,
            CorreoVerificado: correoVerificado,
            TelefonoVerificado: telefonoVerificado,
            PuedePublicarYComprar: correoVerificado && telefonoVerificado);
    }

    private static string NormalizarCanal(string canalRuta)
    {
        return canalRuta?.Trim().ToLowerInvariant() switch
        {
            "correo" or "email" => "Correo",
            "telefono" or "teléfono" or "sms" => "Telefono",
            _ => throw new DomainException("Canal de verificación inválido. Valores permitidos: 'correo' o 'telefono'.")
        };
    }

    private static string EnmascararDestino(string canalCanonico, string destino)
    {
        if (canalCanonico == "Correo")
        {
            var partes = destino.Split('@');
            if (partes.Length != 2 || partes[0].Length == 0) return "***";
            var usuario = partes[0];
            var visible = usuario.Length <= 2 ? usuario[..1] : usuario[..2];
            return $"{visible}***@{partes[1]}";
        }

        return destino.Length <= 4
            ? "****"
            : $"{new string('*', destino.Length - 4)}{destino[^4..]}";
    }
}
