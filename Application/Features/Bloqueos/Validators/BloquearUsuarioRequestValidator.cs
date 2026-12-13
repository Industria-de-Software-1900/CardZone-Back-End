using Application.Features.Bloqueos.DTOs;
using FluentValidation;

namespace Application.Features.Bloqueos.Validators;

public class BloquearUsuarioRequestValidator : AbstractValidator<BloquearUsuarioRequest>
{
    public BloquearUsuarioRequestValidator()
    {
        RuleFor(x => x.UsuarioId).NotEmpty().WithMessage("Indica el usuario a bloquear.");
    }
}
