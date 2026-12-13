using Application.Features.Mensajes.DTOs;
using FluentValidation;

namespace Application.Features.Mensajes.Validators;

/// <summary>Igual que el front: de 1 a 1000 caracteres sin contar espacios de los extremos.</summary>
public class EnviarMensajeTextoRequestValidator : AbstractValidator<EnviarMensajeTextoRequest>
{
    public const int MaximoCaracteres = 1000;

    public EnviarMensajeTextoRequestValidator()
    {
        RuleFor(x => (x.Texto ?? string.Empty).Trim())
            .NotEmpty().WithMessage("Escribe un mensaje.")
            .MaximumLength(MaximoCaracteres).WithMessage($"El mensaje no puede superar {MaximoCaracteres} caracteres.")
            .OverridePropertyName(nameof(EnviarMensajeTextoRequest.Texto));
    }
}

public class ListarMensajesQueryValidator : AbstractValidator<ListarMensajesQuery>
{
    public const int LimiteMaximo = 200;

    public ListarMensajesQueryValidator()
    {
        RuleFor(x => x.Limite)
            .InclusiveBetween(1, LimiteMaximo)
            .WithMessage($"El límite debe estar entre 1 y {LimiteMaximo}.");
    }
}

public class AbrirConversacionRequestValidator : AbstractValidator<AbrirConversacionRequest>
{
    public AbrirConversacionRequestValidator()
    {
        RuleFor(x => x.PublicacionId).NotEmpty().WithMessage("Indica la publicación.");
    }
}
