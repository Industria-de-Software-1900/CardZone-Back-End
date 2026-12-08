using Application.Features.Catalogos.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Core.Constants;
using FluentValidation;

namespace Application.Features.Publicaciones.Validators;

public class DetalleVideojuegoValidator : AbstractValidator<DetalleVideojuegoRequest>
{
    private readonly IObtenerCatalogosPublicacion _catalogos;

    public DetalleVideojuegoValidator(IObtenerCatalogosPublicacion catalogos)
    {
        _catalogos = catalogos;

        RuleFor(x => x.PlataformaId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La plataforma es obligatoria.")
            .MustAsync(PlataformaActivaAsync).WithMessage("La plataforma seleccionada no existe o no está activa.");

        RuleFor(x => x.Region)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La región es obligatoria.")
            .Must(region => RegionesVideojuego.Todas.Contains(region))
            .WithMessage($"La región debe ser una de: {string.Join(", ", RegionesVideojuego.Todas)}.");

        RuleFor(x => x.ContenidoCaja)
            .MaximumLength(200).WithMessage("El contenido de la caja no puede exceder los 200 caracteres.")
            .When(x => x.ContenidoCaja is not null);
    }

    private async Task<bool> PlataformaActivaAsync(short plataformaId, CancellationToken cancellationToken)
    {
        var catalogos = await _catalogos.EjecutarAsync(cancellationToken);
        return catalogos.Plataformas.Any(p => p.Id == plataformaId);
    }
}
