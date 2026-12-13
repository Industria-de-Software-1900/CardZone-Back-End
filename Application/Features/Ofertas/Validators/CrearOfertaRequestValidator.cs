using Application.Features.Ofertas.DTOs;
using FluentValidation;

namespace Application.Features.Ofertas.Validators;

public class CrearOfertaRequestValidator : AbstractValidator<CrearOfertaRequest>
{
    public CrearOfertaRequestValidator()
    {
        RuleFor(x => x.PublicacionId).NotEmpty().WithMessage("Indica la publicación.");
        RuleFor(x => x.Monto).GreaterThan(0).WithMessage("El monto debe ser mayor que cero.");
    }
}
