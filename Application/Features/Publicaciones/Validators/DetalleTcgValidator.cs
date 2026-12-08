using Application.Features.Catalogos.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Core.Constants;
using FluentValidation;

namespace Application.Features.Publicaciones.Validators;

public class DetalleTcgValidator : AbstractValidator<DetalleTcgRequest>
{
    private readonly IObtenerCatalogosPublicacion _catalogos;

    public DetalleTcgValidator(IObtenerCatalogosPublicacion catalogos)
    {
        _catalogos = catalogos;

        RuleFor(x => x.JuegoId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El juego es obligatorio.")
            .MustAsync(JuegoActivoAsync).WithMessage("El juego seleccionado no existe o no está activo.");

        RuleFor(x => x.SetEdicion)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El set o edición es obligatorio.")
            .MaximumLength(80).WithMessage("El set o edición no puede exceder los 80 caracteres.");

        RuleFor(x => x.Idioma)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El idioma es obligatorio.")
            .Must(idioma => IdiomasCarta.Todos.Contains(idioma))
            .WithMessage($"El idioma debe ser uno de: {string.Join(", ", IdiomasCarta.Todos)}.");

        RuleFor(x => x.NumeroCarta)
            .MaximumLength(20).WithMessage("El número de carta no puede exceder los 20 caracteres.")
            .When(x => x.NumeroCarta is not null);
    }

    private async Task<bool> JuegoActivoAsync(short juegoId, CancellationToken cancellationToken)
    {
        var catalogos = await _catalogos.EjecutarAsync(cancellationToken);
        return catalogos.Juegos.Any(j => j.Id == juegoId);
    }
}
