using System;
using Application.Common.Interfaces;
using Application.Features.Cuentas.DTOs;
using Application.Features.Cuentas.Interfaces;
using FluentValidation;

namespace Application.Features.Cuentas.Services;

public class CerrarSesion : ICerrarSesion
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IJwtGenerator _jwtGenerator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RefreshTokenRequest> _validator;

    public CerrarSesion(
        IRefreshTokenRepository refreshTokenRepository,
        IJwtGenerator jwtGenerator,
        IUnitOfWork unitOfWork,
        IValidator<RefreshTokenRequest> validator)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _jwtGenerator = jwtGenerator;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task EjecutarAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var hash = _jwtGenerator.CalcularHashRefreshToken(request.RefreshToken.Trim());
        var token = await _refreshTokenRepository.ObtenerPorHashAsync(hash, cancellationToken);

        if (token is not null && !token.EstaRevocado)
        {
            token.Revocar();
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
