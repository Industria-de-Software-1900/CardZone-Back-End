using System;
using Application.Features.Cuentas.DTOs;
using FluentValidation;

namespace Application.Features.Cuentas.Validators;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.UsuarioCorreo)
            .NotEmpty().WithMessage("Debe Ingresar su usuario o correo electronico")
            .MaximumLength(256);

        RuleFor(x => x.Contrasena)
            .NotEmpty().WithMessage("La contraseña es obligatoria");
    }
}
