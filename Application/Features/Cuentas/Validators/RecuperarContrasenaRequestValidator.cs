using System;
using Application.Features.Cuentas.DTOs;
using FluentValidation;

namespace Application.Features.Cuentas.Validators;

public class RecuperarContrasenaRequestValidator : AbstractValidator<RecuperarContrasenaRequest>
{
    public RecuperarContrasenaRequestValidator()
    {
        RuleFor(x => x.Correo)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El formato del correo electrónico no es válido.")
            .MaximumLength(256);
    }
}
