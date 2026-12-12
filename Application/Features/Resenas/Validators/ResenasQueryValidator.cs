using Application.Features.Resenas.DTOs;
using Core.Constants;
using FluentValidation;

namespace Application.Features.Resenas.Validators;

public class ResenasQueryValidator : AbstractValidator<ResenasQuery>
{
    public const int TamanoPaginaMaximo = 50;

    public ResenasQueryValidator()
    {
        RuleFor(x => x.Rol)
            .Must(r => RolesResena.Todos.Contains(r!))
            .WithMessage($"El rol debe ser uno de: {string.Join(", ", RolesResena.Todos)}.")
            .When(x => x.Rol is not null);

        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1).WithMessage("La página debe ser mayor o igual a 1.");

        RuleFor(x => x.TamanoPagina)
            .InclusiveBetween(1, TamanoPaginaMaximo)
            .WithMessage($"El tamaño de página debe estar entre 1 y {TamanoPaginaMaximo}.");
    }
}
