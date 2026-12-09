using Application.Features.Catalogos.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Core.Enums;
using FluentValidation;
using FluentValidation.Results;

namespace Application.Features.Publicaciones.Validators;

/// <summary>
/// Valida la condición declarada contra guia_condicion y exige el detalle que corresponde al tipo de la categoría.
/// </summary>
public class DatosCategoriaRequestValidator : AbstractValidator<IDatosCategoriaPublicacion>
{
    private readonly IObtenerCatalogosPublicacion _catalogos;

    public DatosCategoriaRequestValidator(
        IObtenerCatalogosPublicacion catalogos,
        IValidator<DetalleTcgRequest> detalleTcgValidator,
        IValidator<DetalleVideojuegoRequest> detalleVideojuegoValidator)
    {
        _catalogos = catalogos;

        RuleFor(x => x.CategoriaId)
            .NotEmpty().WithMessage("La categoría es obligatoria.");

        RuleFor(x => x.CondicionDeclarada)
            .NotEmpty().WithMessage("La condición declarada es obligatoria.");

        RuleFor(x => x)
            .CustomAsync(ValidarSegunCategoriaAsync)
            .When(x => x.CategoriaId != 0 && !string.IsNullOrWhiteSpace(x.CondicionDeclarada));

        RuleFor(x => x.DetalleTcg)
            .SetValidator((IValidator<DetalleTcgRequest?>)detalleTcgValidator)
            .When(x => x.DetalleTcg is not null);

        RuleFor(x => x.DetalleVideojuego)
            .SetValidator((IValidator<DetalleVideojuegoRequest?>)detalleVideojuegoValidator)
            .When(x => x.DetalleVideojuego is not null);
    }

    private async Task ValidarSegunCategoriaAsync(
        IDatosCategoriaPublicacion request,
        ValidationContext<IDatosCategoriaPublicacion> context,
        CancellationToken cancellationToken)
    {
        var catalogos = await _catalogos.EjecutarAsync(cancellationToken);
        var categoria = catalogos.Categorias.FirstOrDefault(c => c.Id == request.CategoriaId);

        if (categoria is null)
        {
            context.AddFailure(new ValidationFailure(nameof(request.CategoriaId), "La categoría seleccionada no existe."));
            return;
        }

        if (categoria.Tipo == nameof(TipoCategoria.Otro))
        {
            context.AddFailure(new ValidationFailure(
                nameof(request.CategoriaId),
                "Por ahora no se pueden publicar artículos de esta categoría."));
            return;
        }

        var condicionValida = catalogos.GuiaCondiciones.TryGetValue(categoria.Tipo, out var condiciones)
            && condiciones.Any(c => c.Codigo == request.CondicionDeclarada);

        if (!condicionValida)
        {
            context.AddFailure(new ValidationFailure(
                nameof(request.CondicionDeclarada),
                $"La condición '{request.CondicionDeclarada}' no existe en la guía de condiciones para {categoria.Tipo}."));
        }

        var esCarta = categoria.Tipo == nameof(TipoCategoria.Carta);

        if (esCarta && request.DetalleTcg is null)
            context.AddFailure(new ValidationFailure(nameof(request.DetalleTcg), "El detalle de la carta es obligatorio para esta categoría."));

        if (esCarta && request.DetalleVideojuego is not null)
            context.AddFailure(new ValidationFailure(nameof(request.DetalleVideojuego), "Esta categoría no admite detalle de videojuego."));

        if (!esCarta && request.DetalleVideojuego is null)
            context.AddFailure(new ValidationFailure(nameof(request.DetalleVideojuego), "El detalle del videojuego es obligatorio para esta categoría."));

        if (!esCarta && request.DetalleTcg is not null)
            context.AddFailure(new ValidationFailure(nameof(request.DetalleTcg), "Esta categoría no admite detalle de carta."));
    }
}
