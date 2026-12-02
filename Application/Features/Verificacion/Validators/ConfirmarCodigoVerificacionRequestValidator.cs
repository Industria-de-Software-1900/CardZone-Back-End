using System;
using Application.Features.Verificacion.DTOs;
using FluentValidation;

namespace Application.Features.Verificacion.Validators;

public class ConfirmarCodigoVerificacionRequestValidator: AbstractValidator<ConfirmarCodigoVerificacionRequest>
{
    public ConfirmarCodigoVerificacionRequestValidator()
    {
        RuleFor(x => x.Codigo)
            .NotEmpty().WithMessage("El código de verificación es obligatorio.")
            .Length(6).WithMessage("El código de verificación debe tener exactamente 6 dígitos.")
            .Matches("^[0-9]{6}$").WithMessage("El código de verificación solo debe contener dígitos numéricos.");
    }
}
