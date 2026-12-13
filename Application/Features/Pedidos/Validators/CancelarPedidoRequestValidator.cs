using Application.Features.Pedidos.DTOs;
using FluentValidation;

namespace Application.Features.Pedidos.Validators;

public class CancelarPedidoRequestValidator : AbstractValidator<CancelarPedidoRequest>
{
    /// <summary>La nota del historial admite 300 caracteres y lleva un prefijo.</summary>
    public const int LongitudMaximaMotivo = 250;

    public CancelarPedidoRequestValidator()
    {
        RuleFor(x => x.Motivo)
            .MaximumLength(LongitudMaximaMotivo)
            .WithMessage($"El motivo admite hasta {LongitudMaximaMotivo} caracteres.");
    }
}
