using Application.Features.Deseos.DTOs;
using FluentValidation;

namespace Application.Features.Deseos.Validators;

public class ListarDeseosQueryValidator : AbstractValidator<ListarDeseosQuery>
{
    public const int TamanoMaximo = 50;

    public ListarDeseosQueryValidator()
    {
        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1).WithMessage("La página debe ser 1 o mayor.");

        RuleFor(x => x.TamanoPagina)
            .InclusiveBetween(1, TamanoMaximo)
            .WithMessage($"El tamaño de página debe estar entre 1 y {TamanoMaximo}.");
    }
}
