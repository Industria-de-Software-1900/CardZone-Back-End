using Application.Features.Reportes.DTOs;
using Core.Constants;
using Core.Entities;
using FluentValidation;

namespace Application.Features.Reportes.Validators;

public class CrearReporteRequestValidator : AbstractValidator<CrearReporteRequest>
{
    public CrearReporteRequestValidator()
    {
        RuleFor(x => x.TipoObjetivo)
            .Must(t => TiposObjetivoReporte.Todos.Contains(t ?? string.Empty, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"El tipo de objetivo debe ser uno de: {string.Join(", ", TiposObjetivoReporte.Todos)}.");

        RuleFor(x => x.ObjetivoId)
            .NotEmpty().WithMessage("Indica qué usuario o publicación reportas.");

        RuleFor(x => x.Motivo)
            .Must(m => MotivosReporte.Todos.Contains(m ?? string.Empty, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"El motivo debe ser uno de: {string.Join(", ", MotivosReporte.Todos)}.");

        RuleFor(x => x.Comentario)
            .MaximumLength(Reporte.ComentarioMaximo)
            .WithMessage($"El comentario no puede superar {Reporte.ComentarioMaximo} caracteres.");
    }
}
