using Application.Features.Busqueda.DTOs;
using FluentValidation;

namespace Application.Features.Busqueda.Validators;

public class BuscarPublicacionesQueryValidator : AbstractValidator<BuscarPublicacionesQuery>
{
    public const int TamanoMaximo = 50;

    public BuscarPublicacionesQueryValidator()
    {
        RuleFor(x => x.Q)
            .MaximumLength(100).WithMessage("El texto de búsqueda no puede exceder los 100 caracteres.");

        RuleFor(x => x.Condicion)
            .MaximumLength(20).WithMessage("La condición no puede exceder los 20 caracteres.");

        RuleFor(x => x.Ciudad)
            .MaximumLength(80).WithMessage("La ciudad no puede exceder los 80 caracteres.");

        RuleFor(x => x.PrecioMin)
            .GreaterThanOrEqualTo(0).WithMessage("El precio mínimo no puede ser negativo.");

        RuleFor(x => x.PrecioMax)
            .GreaterThanOrEqualTo(0).WithMessage("El precio máximo no puede ser negativo.");

        RuleFor(x => x.PrecioMax)
            .GreaterThanOrEqualTo(x => x.PrecioMin)
            .WithMessage("El precio máximo debe ser mayor o igual al mínimo.")
            .When(x => x.PrecioMin is not null && x.PrecioMax is not null);

        RuleFor(x => x.Orden)
            .Must(o => o is not null && OrdenBusqueda.Todos.Contains(o.Trim().ToLowerInvariant()))
            .WithMessage($"El orden debe ser uno de: {string.Join(", ", OrdenBusqueda.Todos)}.");

        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1).WithMessage("La página debe ser mayor o igual a 1.");

        RuleFor(x => x.Tamano)
            .InclusiveBetween(1, TamanoMaximo)
            .WithMessage($"El tamaño de página debe estar entre 1 y {TamanoMaximo}.");
    }
}
