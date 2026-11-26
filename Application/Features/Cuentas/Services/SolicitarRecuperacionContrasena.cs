using System;
using Application.Common.Interfaces;
using Application.Features.Cuentas.DTOs;
using FluentValidation;
using Application.Common.Options;
using Microsoft.Extensions.Options;

namespace Application.Features.Cuentas.Services;

public class SolicitarRecuperacionContrasena : ISolicitarRecuperacionContrasena
{
    private readonly IIdentityService _identityService;
    private readonly IServicioCorreo _servicioCorreo;
    private readonly RecuperacionContrasenaOptions _options;
    private readonly IValidator<RecuperarContrasenaRequest> _validator;

    public SolicitarRecuperacionContrasena(
        IIdentityService identityService,
        IServicioCorreo servicioCorreo,
        IOptions<RecuperacionContrasenaOptions> options,
        IValidator<RecuperarContrasenaRequest> validator)
    {
        _identityService = identityService;
        _servicioCorreo = servicioCorreo;
        _options = options.Value;
        _validator = validator;
    }

    public async Task EjecutarAsync(
        RecuperarContrasenaRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var correoLimpio = request.Correo.Trim();
        var (existe, nombreUsuario, tokenCodificado) =
            await _identityService.GenerarTokenRestablecimientoAsync(correoLimpio, cancellationToken);

        if (!existe)
        {
            return;
        }

        var frontendBaseUrl = _options.FrontendBaseUrl.TrimEnd('/');
        var enlace = $"{frontendBaseUrl}/restablecer-contrasena?correo={Uri.EscapeDataString(correoLimpio)}&token={tokenCodificado}";

        await _servicioCorreo.EnviarRecuperacionContrasenaAsync(
            
            correoLimpio,
            nombreUsuario,
            enlace,
            cancellationToken);
    }
}
