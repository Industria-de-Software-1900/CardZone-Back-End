using System;
using Application.Features.Cuentas.DTOs;
using FluentValidation;

namespace Application.Features.Cuentas.Validators;

public class RestablecerContrasenaRequestValidator : AbstractValidator<RestablecerContrasenaRequest>
{
    public RestablecerContrasenaRequestValidator()
    {
        RuleFor(x => x.Correo)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El formato del correo electrónico no es válido.")
            .MaximumLength(256);

        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("El token de restablecimiento es obligatorio.");

        RuleFor(x => x.NuevaContrasena)
            .AplicarReglasContrasena();
    }
}
