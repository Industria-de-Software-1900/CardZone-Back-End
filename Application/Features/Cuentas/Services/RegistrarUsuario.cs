using Application.Common.Interfaces;
using Application.Features.Cards.DTOs;
using Application.Features.Cuentas.Interfaces;
using Core.Exceptions;
using FluentValidation;

namespace CardZone.Application.Features.Cuentas.Services;

public class RegistrarUsuario : IRegistrarUsuario
{
    private const string RolPorDefecto = "Comprador";

    private readonly IIdentityService _identityService;
    private readonly IVerificationService _verificationService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RegistroRequest> _validator;

    public RegistrarUsuario(
        IIdentityService identityService,
        IVerificationService verificationService,
        IUnitOfWork unitOfWork,
        IValidator<RegistroRequest> validator)
    {
        _identityService = identityService;
        _verificationService = verificationService;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<RegistroResponse> EjecutarAsync(
        RegistroRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var usuarioLimpio = request.Usuario.Trim();
        var correoLimpio = request.Correo.Trim();
        var ciudadLimpia = request.Ciudad.Trim();
        var telefonoLimpio = string.IsNullOrWhiteSpace(request.Telefono)
            ? null
            : request.Telefono.Trim();

        if (await _identityService.ExisteNombreUsuarioAsync(usuarioLimpio, cancellationToken))
        {
            throw new ConflictException("usuario", $"El nombre de usuario '{usuarioLimpio}' ya está en uso.");
        }

        if (await _identityService.ExisteCorreoAsync(correoLimpio, cancellationToken))
        {
            throw new ConflictException("correo", $"El correo '{correoLimpio}' ya está registrado.");
        }

        if (telefonoLimpio is not null && await _identityService.ExisteTelefonoAsync(telefonoLimpio, cancellationToken))
        {
            throw new ConflictException("telefono", $"El teléfono '{telefonoLimpio}' ya está registrado.");
        }

        Guid nuevoUsuarioId = Guid.Empty;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var (exitoso, usuarioId, errores) = await _identityService.CrearUsuarioConRolAsync(
                usuarioLimpio,
                correoLimpio,
                request.Contrasena,
                ciudadLimpia,
                telefonoLimpio,
                RolPorDefecto,
                ct);

            if (!exitoso)
            {
                throw new DomainException(string.Join("; ", errores));
            }

            nuevoUsuarioId = usuarioId;

            await _verificationService.GenerarYEnviarCodigoCorreoAsync(usuarioId, correoLimpio, ct);
        }, cancellationToken);

        return new RegistroResponse(nuevoUsuarioId);
    }
}