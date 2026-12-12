using Application.Features.Pagos.DTOs;
using FluentValidation;

namespace Application.Features.Pagos.Validators;

public class SubirComprobanteRequestValidator : AbstractValidator<SubirComprobanteRequest>
{
    public SubirComprobanteRequestValidator()
    {
        RuleFor(x => x.PedidoId)
            .NotEmpty().WithMessage("El pedido es obligatorio.");

        RuleFor(x => x.Archivo)
            .NotNull().WithMessage("Debes adjuntar el comprobante en el campo 'archivo'.")
            .Custom((archivo, contexto) =>
            {
                if (archivo is null)
                    return;

                var error = ValidadorArchivoComprobante.Validar(
                    archivo.Contenido, archivo.NombreArchivo, archivo.ContentType, archivo.TamanoBytes);
                if (error is not null)
                    contexto.AddFailure(error);
            });
    }
}
