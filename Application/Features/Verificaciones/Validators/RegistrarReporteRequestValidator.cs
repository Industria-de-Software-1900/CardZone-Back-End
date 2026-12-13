using Application.Features.Verificaciones.DTOs;
using FluentValidation;

namespace Application.Features.Verificaciones.Validators;

/// <summary>Mismas reglas que el formulario del verificador en el front.</summary>
public class RegistrarReporteRequestValidator : AbstractValidator<RegistrarReporteRequest>
{
    public const int ObservacionesMinimoRechazo = 10;
    public const int ObservacionesMaximo = 500;

    public RegistrarReporteRequestValidator()
    {
        RuleFor(x => x.CondicionVerificada)
            .NotEmpty().WithMessage("Selecciona la condición verificada.")
            .When(x => x.Autentico);

        RuleFor(x => (x.Observaciones ?? string.Empty).Trim())
            .MinimumLength(ObservacionesMinimoRechazo)
            .WithMessage($"Explica por qué no es auténtico (mínimo {ObservacionesMinimoRechazo} caracteres).")
            .When(x => !x.Autentico)
            .OverridePropertyName(nameof(RegistrarReporteRequest.Observaciones));

        RuleFor(x => x.Observaciones)
            .MaximumLength(ObservacionesMaximo)
            .WithMessage($"Las observaciones admiten máximo {ObservacionesMaximo} caracteres.");
    }
}
