using Application.Features.Ofertas.DTOs;
using FluentValidation;

namespace Application.Features.Ofertas.Validators;

public class MontoOfertaRequestValidator : AbstractValidator<MontoOfertaRequest>
{
    public MontoOfertaRequestValidator()
    {
        RuleFor(x => x.Monto).GreaterThan(0).WithMessage("El monto debe ser mayor que cero.");
    }
}
