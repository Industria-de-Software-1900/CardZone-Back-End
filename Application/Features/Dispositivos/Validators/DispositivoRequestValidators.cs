using Application.Features.Dispositivos.DTOs;
using Core.Constants;
using Core.Entities;
using FluentValidation;

namespace Application.Features.Dispositivos.Validators;

public class RegistrarDispositivoRequestValidator : AbstractValidator<RegistrarDispositivoRequest>
{
    public RegistrarDispositivoRequestValidator()
    {
        RuleFor(x => x.Token).TokenValido();

        RuleFor(x => x.Plataforma)
            .Must(p => PlataformasDispositivo.Todas.Contains(p ?? string.Empty, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"La plataforma debe ser una de: {string.Join(", ", PlataformasDispositivo.Todas)}.");
    }
}

public class QuitarDispositivoRequestValidator : AbstractValidator<QuitarDispositivoRequest>
{
    public QuitarDispositivoRequestValidator()
    {
        RuleFor(x => x.Token).TokenValido();
    }
}

internal static class TokenDispositivoRules
{
    public static IRuleBuilderOptions<T, string> TokenValido<T>(this IRuleBuilder<T, string> rule) => rule
        .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("El token es obligatorio.")
        .Must(t => t is null || t.Trim().Length <= DispositivoUsuario.TokenMaximo)
        .WithMessage($"El token no puede superar {DispositivoUsuario.TokenMaximo} caracteres.");
}
