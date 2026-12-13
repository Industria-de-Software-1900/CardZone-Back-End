using System;
using Application.Common.Interfaces;
using Application.Features.Cuentas.DTOs;
using Application.Features.Cuentas.Interfaces;
using Core.Events;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Cuentas.Services;

public class RestablecerContrasena : IRestablecerContrasena
{
    private readonly IIdentityService _identityService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RestablecerContrasenaRequest> _validator;
    private readonly IPublicadorEventos _eventos;
    private readonly TimeProvider _timeProvider;

    public RestablecerContrasena(
        IIdentityService identityService,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        IValidator<RestablecerContrasenaRequest> validator,
        IPublicadorEventos eventos,
        TimeProvider timeProvider)
    {
        _identityService = identityService;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
        _eventos = eventos;
        _timeProvider = timeProvider;
    }

    public async Task EjecutarAsync(
        RestablecerContrasenaRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var (exitoso, usuarioId, errores) = await _identityService.RestablecerContrasenaAsync(
            request.Correo.Trim(),
            request.Token.Trim(),
            request.NuevaContrasena,
            cancellationToken);

        if (!exitoso)
        {
            throw new DomainException(
                errores.FirstOrDefault() ?? "El enlace de restablecimiento es inválido o ha expirado.");
        }

        // Revoca todas las sesiones activas (cardzone.token_refresh) del usuario
        await _refreshTokenRepository.RevocarTodosPorUsuarioAsync(usuarioId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _eventos.PublicarAsync(new ContrasenaRestablecida(usuarioId, _timeProvider.GetUtcNow()), cancellationToken);
    }
}
