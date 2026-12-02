using System;
using Application.Features.Usuarios.DTOs;
using FluentValidation;

namespace Application.Features.Usuarios.Validators;

public class ActualizarPerfilRequestValidator : AbstractValidator<ActualizarPerfilRequest>
{
    public ActualizarPerfilRequestValidator()
    {
        RuleFor(x => x.NombreUsuario)
            .NotEmpty().WithMessage("El nombre de usuario es obligatorio.")
            .MinimumLength(3).WithMessage("El nombre de usuario debe tener al menos 3 caracteres.")
            .MaximumLength(20).WithMessage("El nombre de usuario no puede exceder los 20 caracteres.")
            .Matches("^[a-zA-Z0-9_-]+$")
            .WithMessage("El nombre de usuario solo puede contener letras, números, guiones y guiones bajos.");

        RuleFor(x => x.Ciudad)
            .NotEmpty().WithMessage("La ciudad es obligatoria.")
            .MaximumLength(80).WithMessage("La ciudad no puede exceder los 80 caracteres.");

        RuleFor(x => x.Descripcion)
            .MaximumLength(300).WithMessage("La descripción no puede exceder los 300 caracteres.")
            .When(x => x.Descripcion is not null);
    }
}
