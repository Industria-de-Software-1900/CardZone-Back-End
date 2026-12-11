using Application.Features.Administracion.DTOs;
using FluentValidation;

namespace Application.Features.Administracion.Validators;

public class ActualizarPrecioRequestValidator : AbstractValidator<ActualizarPrecioRequest>
{
    /// <summary>Margen para la diferencia de reloj entre el cliente y el servidor.</summary>
    public static readonly TimeSpan ToleranciaReloj = TimeSpan.FromMinutes(1);

    public ActualizarPrecioRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(r => r.Monto)
            .GreaterThan(0).WithMessage("El monto debe ser mayor a 0.")
            .PrecisionScale(12, 2, ignoreTrailingZeros: true)
            .WithMessage("El monto admite hasta 10 enteros y 2 decimales.");

        RuleFor(r => r.VigenteDesde)
            .Must(fecha => fecha is null || fecha.Value >= timeProvider.GetUtcNow() - ToleranciaReloj)
            .WithMessage("La fecha de vigencia no puede estar en el pasado: el historial no se reescribe.");
    }
}
