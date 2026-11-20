using System;
using Application.Common.Interfaces;
using Application.Features.Cuentas.DTOs;
using Application.Features.Cuentas.Interfaces;
using Core.Entities;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Cuentas.Services;

public class IniciarSesion : IIniciarSesion
{
    private readonly IIdentityService _identityService;
    private readonly IJwtGenerator _jwtGenerator;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<LoginRequest> _validator;

    public IniciarSesion(
        IIdentityService identityService,
        IJwtGenerator jwtGenerator,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        IValidator<LoginRequest> validator)
    {
        _identityService = identityService;
        _jwtGenerator = jwtGenerator;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<AuthTokensResponse> EjecutarAsync(
        LoginRequest request,
        string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var usuario = await _identityService.AutenticarAsync(
            request.UsuarioCorreo.Trim(),
            request.Contrasena,
            cancellationToken);

        // Respuesta 401 genérica: nunca revela si falló el usuario, la contraseña o si hay bloqueo
        if (usuario is null)
        {
            throw new UnauthorizedException("Credenciales inválidas.");
        }

        var accessToken = _jwtGenerator.GenerarAccessToken(usuario.Id, usuario.NombreUsuario, usuario.Roles);
        var refreshGenerado = _jwtGenerator.GenerarRefreshToken();

        var dispositivo = request.Dispositivo ?? userAgent;
        var entidadRefresh = TokenRefresh.Crear(
            usuario.Id,
            refreshGenerado.TokenHash,
            refreshGenerado.Vigencia,
            dispositivo);

        await _refreshTokenRepository.AgregarAsync(entidadRefresh, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthTokensResponse(
            AccessToken: accessToken.Token,
            AccessTokenExpiraEn: accessToken.ExpiraEn,
            RefreshToken: refreshGenerado.TokenPlano
        );
    }
}
