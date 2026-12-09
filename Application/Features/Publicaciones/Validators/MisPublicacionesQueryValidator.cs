using Application.Features.Publicaciones.DTOs;
using Core.Constants;
using FluentValidation;

namespace Application.Features.Publicaciones.Validators;

public class MisPublicacionesQueryValidator : AbstractValidator<MisPublicacionesQuery>
{
    public const int TamanoPaginaMaximo = 50;

    public MisPublicacionesQueryValidator()
    {
        RuleFor(x => x.Estado)
            .Must(e => EstadosPublicacion.Todos.Contains(e))
            .WithMessage($"El estado debe ser uno de: {string.Join(", ", EstadosPublicacion.Todos)}.")
            .When(x => x.Estado is not null);

        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1).WithMessage("La página debe ser mayor o igual a 1.");

        RuleFor(x => x.TamanoPagina)
            .InclusiveBetween(1, TamanoPaginaMaximo)
            .WithMessage($"El tamaño de página debe estar entre 1 y {TamanoPaginaMaximo}.");
    }
}
