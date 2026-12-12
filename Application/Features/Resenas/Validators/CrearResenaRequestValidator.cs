using Application.Features.Resenas.DTOs;
using Core.Entities;
using FluentValidation;

namespace Application.Features.Resenas.Validators;

public class CrearResenaRequestValidator : AbstractValidator<CrearResenaRequest>
{
    public CrearResenaRequestValidator()
    {
        RuleFor(x => x.Estrellas)
            .InclusiveBetween(Resena.EstrellasMinima, Resena.EstrellasMaxima)
            .WithMessage($"Las estrellas deben estar entre {Resena.EstrellasMinima} y {Resena.EstrellasMaxima}.");

        RuleFor(x => x.Comentario)
            .MaximumLength(Resena.ComentarioMaximo)
            .WithMessage($"El comentario no puede superar {Resena.ComentarioMaximo} caracteres.");
    }
}
