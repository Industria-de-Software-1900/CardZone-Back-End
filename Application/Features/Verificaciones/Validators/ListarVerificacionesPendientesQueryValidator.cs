using Application.Features.Verificaciones.DTOs;
using FluentValidation;

namespace Application.Features.Verificaciones.Validators;

public class ListarVerificacionesPendientesQueryValidator : AbstractValidator<ListarVerificacionesPendientesQuery>
{
    public const int TamanoMaximo = 50;

    public ListarVerificacionesPendientesQueryValidator()
    {
        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1).WithMessage("La página debe ser 1 o mayor.");

        RuleFor(x => x.Tamano)
            .InclusiveBetween(1, TamanoMaximo)
            .WithMessage($"El tamaño de página debe estar entre 1 y {TamanoMaximo}.");
    }
}
