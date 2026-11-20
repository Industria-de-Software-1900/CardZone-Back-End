using System;
using Application.Features.Cuentas.DTOs;
using FluentValidation;

namespace Application.Features.Cuentas.Validators;

public class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage("El Refresh token es obligatorio.");
    }
}
