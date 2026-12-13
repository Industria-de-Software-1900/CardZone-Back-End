using Application.Features.Notificaciones.DTOs;
using Core.Rules;
using FluentValidation;

namespace Application.Features.Notificaciones.Validators;

public class ActualizarPreferenciasRequestValidator : AbstractValidator<ActualizarPreferenciasRequest>
{
    public ActualizarPreferenciasRequestValidator()
    {
        RuleFor(x => x.Preferencias)
            .NotEmpty().WithMessage("Envía al menos una preferencia.");

        RuleFor(x => x.Preferencias)
            .Must(p => p!.Select(x => x.Tipo).Distinct(StringComparer.Ordinal).Count() == p!.Count)
            .WithMessage("Cada tipo de aviso solo puede aparecer una vez.")
            .When(x => x.Preferencias is { Count: > 0 });

        RuleForEach(x => x.Preferencias)
            .Must(p => CatalogoNotificaciones.Tipos.Any(t => t.EnPreferencias && t.Tipo == p.Tipo))
            .WithMessage((_, p) => $"El tipo de aviso '{p.Tipo}' no existe.");
    }
}
