using Application.Features.Pagos.DTOs;
using Core.Rules;
using FluentValidation;

namespace Application.Features.Pagos.Validators;

public class RechazarPagoRequestValidator : AbstractValidator<RechazarPagoRequest>
{
    public RechazarPagoRequestValidator()
    {
        RuleFor(x => x.Motivo)
            .MaximumLength(NotaRechazoPago.LongitudMaximaMotivo)
            .WithMessage($"El motivo no puede exceder los {NotaRechazoPago.LongitudMaximaMotivo} caracteres.")
            .When(x => x.Motivo is not null);
    }
}
