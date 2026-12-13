using Application.Features.Administracion.DTOs;
using FluentValidation;

namespace Application.Features.Administracion.Validators;

/// <summary>Reglas comunes: página, tamaño (1 a 100) y rango de fechas en orden.</summary>
public abstract class FiltroPaginadoAdminValidator<T> : AbstractValidator<T> where T : FiltroPaginadoAdmin
{
    public const int TamanoMaximo = 100;
    public const int LongitudMaximaTexto = 100;

    protected FiltroPaginadoAdminValidator()
    {
        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1).WithMessage("La página debe ser 1 o mayor.");

        RuleFor(x => x.TamanoPagina)
            .InclusiveBetween(1, TamanoMaximo)
            .WithMessage($"El tamaño de página debe estar entre 1 y {TamanoMaximo}.");

        RuleFor(x => x.Hasta)
            .GreaterThan(x => x.Desde)
            .When(x => x.Desde.HasValue && x.Hasta.HasValue)
            .WithMessage("'hasta' debe ser posterior a 'desde'.");
    }

    protected void ValorDe(System.Linq.Expressions.Expression<Func<T, string?>> campo, IReadOnlyList<string> permitidos, string nombre)
    {
        RuleFor(campo)
            .Must(v => v is null || permitidos.Contains(v))
            .WithMessage($"{nombre} debe ser uno de: {string.Join(", ", permitidos)}.");
    }

    protected void TextoCorto(System.Linq.Expressions.Expression<Func<T, string?>> campo)
    {
        RuleFor(campo)
            .MaximumLength(LongitudMaximaTexto)
            .WithMessage($"El texto de búsqueda admite hasta {LongitudMaximaTexto} caracteres.");
    }
}
