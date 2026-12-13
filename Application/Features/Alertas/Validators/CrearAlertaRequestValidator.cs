using Application.Features.Alertas.DTOs;
using Core.Entities;
using FluentValidation;

namespace Application.Features.Alertas.Validators;

public class CrearAlertaRequestValidator : AbstractValidator<CrearAlertaRequest>
{
    public CrearAlertaRequestValidator()
    {
        RuleFor(x => x)
            .Must(TieneAlgunCriterio)
            .WithName("alerta")
            .WithMessage("Indica al menos un criterio: texto, categoría, condición, ciudad o precio máximo.");

        RuleFor(x => x.Texto)
            .MaximumLength(AlertaBusqueda.LongitudMaximaTexto)
            .WithMessage($"El texto no puede exceder los {AlertaBusqueda.LongitudMaximaTexto} caracteres.");

        RuleFor(x => x.Categoria)
            .MaximumLength(40).WithMessage("La categoría no es válida.");

        RuleFor(x => x.Categoria)
            .NotEmpty().WithMessage("Para filtrar por condición indica también la categoría.")
            .When(x => x.Condicion is { Count: > 0 });

        RuleForEach(x => x.Condicion)
            .NotEmpty().WithMessage("La condición no puede estar vacía.");

        RuleFor(x => x.Ciudad)
            .MaximumLength(80).WithMessage("La ciudad no puede exceder los 80 caracteres.");

        RuleFor(x => x.PrecioMaximo)
            .GreaterThan(0).WithMessage("El precio máximo debe ser mayor a 0.")
            .PrecisionScale(12, 2, true).WithMessage("El precio máximo admite hasta 10 enteros y 2 decimales.")
            .When(x => x.PrecioMaximo.HasValue);
    }

    private static bool TieneAlgunCriterio(CrearAlertaRequest r) =>
        !string.IsNullOrWhiteSpace(r.Texto)
        || !string.IsNullOrWhiteSpace(r.Categoria)
        || r.Condicion is { Count: > 0 }
        || !string.IsNullOrWhiteSpace(r.Ciudad)
        || r.PrecioMaximo.HasValue;
}
