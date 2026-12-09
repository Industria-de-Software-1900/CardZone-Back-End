using Application.Features.Publicaciones.DTOs;
using Core.Constants;
using FluentValidation;

namespace Application.Features.Publicaciones.Validators;

public class CrearPublicacionRequestValidator : AbstractValidator<CrearPublicacionRequest>
{
    private const int MinimoFotos = 2;
    private const int MaximoFotos = 4;

    public CrearPublicacionRequestValidator(IValidator<IDatosCategoriaPublicacion> datosCategoriaValidator)
    {
        Include(datosCategoriaValidator);

        RuleFor(x => x.Titulo)
            .NotEmpty().WithMessage("El título es obligatorio.")
            .MaximumLength(120).WithMessage("El título no puede exceder los 120 caracteres.");

        RuleFor(x => x.Descripcion)
            .MaximumLength(1000).WithMessage("La descripción no puede exceder los 1000 caracteres.")
            .When(x => x.Descripcion is not null);

        ReglasFotos();
        ReglasPrecioYModalidad();

        RuleFor(x => x.TipoEntrega)
            .NotEmpty().WithMessage("Indica al menos un tipo de entrega.");

        RuleForEach(x => x.TipoEntrega)
            .Must(t => TiposEntregaPublicacion.Todos.Contains(t))
            .WithMessage($"El tipo de entrega debe ser uno de: {string.Join(", ", TiposEntregaPublicacion.Todos)}.");

        RuleFor(x => x.TipoEntrega)
            .Must(SinRepetidos).WithMessage("Los tipos de entrega no pueden repetirse.")
            .When(x => x.TipoEntrega is not null);

        RuleFor(x => x.CostoEnvio)
            .GreaterThanOrEqualTo(0).WithMessage("El costo de envío no puede ser negativo.")
            .PrecisionScale(12, 2, true).WithMessage("El costo de envío admite hasta 10 enteros y 2 decimales.");

        RuleFor(x => x.Ciudad)
            .NotEmpty().WithMessage("La ciudad es obligatoria.")
            .MaximumLength(80).WithMessage("La ciudad no puede exceder los 80 caracteres.");
    }

    private void ReglasFotos()
    {
        RuleFor(x => x.Fotos)
            .NotEmpty().WithMessage("Debes subir al menos la foto del frente y la del reverso.");

        RuleForEach(x => x.Fotos).ChildRules(foto =>
        {
            foto.RuleFor(f => f.Url)
                .NotEmpty().WithMessage("La URL de la foto es obligatoria.")
                .MaximumLength(500).WithMessage("La URL de la foto no puede exceder los 500 caracteres.")
                .Must(EsUrlHttp).WithMessage("La URL de la foto no es válida.");

            foto.RuleFor(f => f.Orden)
                .InclusiveBetween((short)1, (short)MaximoFotos)
                .WithMessage($"El orden de la foto debe estar entre 1 y {MaximoFotos}.");
        });

        When(x => x.Fotos is { Count: > 0 }, () =>
        {
            RuleFor(x => x.Fotos)
                .Must(f => f is { Count: >= MinimoFotos and <= MaximoFotos })
                .WithMessage($"La publicación debe tener entre {MinimoFotos} y {MaximoFotos} fotos.")
                .Must(OrdenesSinRepetir)
                .WithMessage("Dos fotos no pueden tener el mismo orden.")
                .Must(f => f is not null && f.Count(x => x.EsReverso) == 1)
                .WithMessage("Debe haber exactamente una foto marcada como reverso.")
                .Must(f => f is not null && f.Any(x => x.Orden == 1 && !x.EsReverso))
                .WithMessage("La foto 1 debe ser el frente del artículo.");
        });
    }

    private void ReglasPrecioYModalidad()
    {
        RuleFor(x => x.Modalidad)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La modalidad es obligatoria.")
            .Must(m => ModalidadesPublicacion.Todas.Contains(m))
            .WithMessage($"La modalidad debe ser una de: {string.Join(", ", ModalidadesPublicacion.Todas)}.");

        RuleFor(x => x.Precio)
            .NotNull().WithMessage("El precio es obligatorio salvo en modalidad Trade.")
            .When(x => x.Modalidad != ModalidadesPublicacion.Trade);

        RuleFor(x => x.Precio)
            .GreaterThan(0).WithMessage("El precio debe ser mayor que 0.")
            .PrecisionScale(12, 2, true).WithMessage("El precio admite hasta 10 enteros y 2 decimales.")
            .When(x => x.Precio is not null);

        RuleFor(x => x.MetodosPago)
            .NotEmpty().WithMessage("Indica al menos un método de pago para vender.")
            .When(x => x.Modalidad is ModalidadesPublicacion.Venta or ModalidadesPublicacion.VentaTrade);

        RuleForEach(x => x.MetodosPago)
            .Must(m => MetodosPagoPublicacion.Todos.Contains(m))
            .WithMessage($"El método de pago debe ser uno de: {string.Join(", ", MetodosPagoPublicacion.Todos)}.");

        RuleFor(x => x.MetodosPago)
            .Must(SinRepetidos).WithMessage("Los métodos de pago no pueden repetirse.")
            .When(x => x.MetodosPago is not null);
    }

    private static bool OrdenesSinRepetir(IReadOnlyList<FotoPublicacionRequest>? fotos) =>
        fotos is not null && fotos.Select(f => f.Orden).Distinct().Count() == fotos.Count;

    private static bool SinRepetidos(IReadOnlyList<string>? valores) =>
        valores is null || valores.Distinct().Count() == valores.Count;

    private static bool EsUrlHttp(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
