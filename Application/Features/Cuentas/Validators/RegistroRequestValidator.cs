using System;
using FluentValidation;
using Application.Features.Cards.DTOs;

namespace Application.Features.Cards.Validators;

public class RegistroRequestValidator : AbstractValidator<RegistroRequest>

{
    public RegistroRequestValidator()

    {
        RuleFor(x => x.Usuario)
            .NotEmpty().WithMessage("El nombre de usuario es obligatorio.")
            .Length(3, 20).WithMessage("El usuario debe tener entre 3 y 20 caracteres.")
            .Matches("^[a-zA-Z0-9_-]+$").WithMessage("El usuario solo admite letras, números, guion y guion bajo.");

        RuleFor(x => x.Correo)
            .NotEmpty().WithMessage("El correo es obligatorio.")
            .EmailAddress().WithMessage("El formato del correo electrónico no es válido.")
            .MaximumLength(256).WithMessage("El correo no puede superar los 256 caracteres.");

        RuleFor(x => x.Contrasena)
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.")
            .Matches(@"\p{Lu}").WithMessage("La contraseña debe contener al menos una letra mayúscula.")
            .Matches("[0-9]").WithMessage("La contraseña debe contener al menos un número.");

        RuleFor(x => x.Ciudad)
            .NotEmpty().WithMessage("La ciudad es obligatoria.")
            .MaximumLength(80).WithMessage("La ciudad no puede superar los 80 caracteres.");

        When(x => !string.IsNullOrWhiteSpace(x.Telefono), () =>
        {
            RuleFor(x => x.Telefono!)
                .MaximumLength(20).WithMessage("El teléfono no puede superar los 20 caracteres.")
                .Matches(@"^\+504\d{8}$").WithMessage("El teléfono debe tener el formato +504 seguido de 8 dígitos.");
        });
    }

}
