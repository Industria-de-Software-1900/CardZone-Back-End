using System;
using Application.Common.Interfaces;
using Application.Features.Cuentas.DTOs;
using Application.Features.Cuentas.Interfaces;
using Core.Entities;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Cuentas.Services;

public class RefrescarToken : IRefrescarToken
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IIdentityService _identityService;
    private readonly IJwtGenerator _jwtGenerator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RefreshTokenRequest> _validator;

    public RefrescarToken(
        IRefreshTokenRepository refreshTokenRepository,
        IIdentityService identityService,
        IJwtGenerator jwtGenerator,
        IUnitOfWork unitOfWork,
        IValidator<RefreshTokenRequest> validator)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _identityService = identityService;
        _jwtGenerator = jwtGenerator;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<AuthTokensResponse> EjecutarAsync(
        RefreshTokenRequest request,
        string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var hashRecibido = _jwtGenerator.CalcularHashRefreshToken(request.RefreshToken.Trim());
        var tokenActual = await _refreshTokenRepository.ObtenerPorHashAsync(hashRecibido, cancellationToken);

        if (tokenActual is null)
        {
            throw new UnauthorizedException("Refresh token inválido o expirado.");
        }

        // Detección de reutilización de token ya revocado: invalida todas las sesiones activas del usuario
        if (tokenActual.EstaRevocado)
        {
            await _refreshTokenRepository.RevocarTodosPorUsuarioAsync(tokenActual.UsuarioId, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Refresh token inválido o expirado.");
        }

        if (!tokenActual.EstaActivo())
        {
            throw new UnauthorizedException("Refresh token inválido o expirado.");
        }

        var usuario = await _identityService.ObtenerPorIdAsync(tokenActual.UsuarioId, cancellationToken)
            ?? throw new UnauthorizedException("Refresh token inválido o expirado.");

        AuthTokensResponse? respuesta = null;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            // Rotación: revoca el refresh token consumido y emite un par nuevo
            tokenActual.Revocar();

            var nuevoAccess = _jwtGenerator.GenerarAccessToken(usuario.Id, usuario.NombreUsuario, usuario.Roles);
            var nuevoRefresh = _jwtGenerator.GenerarRefreshToken();

            var nuevaEntidad = TokenRefresh.Crear(
                usuario.Id,
                nuevoRefresh.TokenHash,
                nuevoRefresh.Vigencia,
                userAgent ?? tokenActual.Dispositivo);

            await _refreshTokenRepository.AgregarAsync(nuevaEntidad, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            respuesta = new AuthTokensResponse(
                AccessToken: nuevoAccess.Token,
                AccessTokenExpiraEn: nuevoAccess.ExpiraEn,
                RefreshToken: nuevoRefresh.TokenPlano
            );
        }, cancellationToken);

        return respuesta!;
    }
}
