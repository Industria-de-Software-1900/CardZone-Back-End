using Application.Features.Ofertas.DTOs;
using FluentValidation;

namespace Application.Features.Ofertas.Validators;

public class CrearOfertaRequestValidator : AbstractValidator<CrearOfertaRequest>
{
    public CrearOfertaRequestValidator()
    {
        RuleFor(x => x.PublicacionId).NotEmpty().WithMessage("Indica la publicación.");
        RuleFor(x => x.Monto).ReglasDeMonto();
    }
}

public class ContraofertarRequestValidator : AbstractValidator<ContraofertarRequest>
{
    public ContraofertarRequestValidator()
    {
        RuleFor(x => x.Monto).ReglasDeMonto();
    }
}

internal static class ReglasMonto
{
    public static IRuleBuilderOptions<T, decimal> ReglasDeMonto<T>(this IRuleBuilder<T, decimal> regla) =>
        regla
            .GreaterThan(0).WithMessage("El monto debe ser mayor a 0.")
            .PrecisionScale(12, 2, ignoreTrailingZeros: true).WithMessage("El monto admite hasta 2 decimales.");
}
