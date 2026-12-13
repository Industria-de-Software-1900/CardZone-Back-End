using Application.Features.Pedidos.DTOs;
using Core.Constants;
using Core.Rules;
using FluentValidation;

namespace Application.Features.Pedidos.Validators;

public class CrearPedidoRequestValidator : AbstractValidator<CrearPedidoRequest>
{
    public CrearPedidoRequestValidator()
    {
        RuleFor(x => x.PublicacionId)
            .NotEmpty().WithMessage("Indica la publicación que quieres comprar.");

        RuleFor(x => x.MetodoPago)
            .Must(m => MetodosPagoPublicacion.Todos.Contains(m))
            .WithMessage($"El método de pago debe ser uno de: {string.Join(", ", MetodosPagoPublicacion.Todos)}.");

        RuleFor(x => x.TipoEntrega)
            .Must(t => TiposEntregaPublicacion.Todos.Contains(t))
            .WithMessage($"El tipo de entrega debe ser uno de: {string.Join(", ", TiposEntregaPublicacion.Todos)}.");

        RuleFor(x => x.TipoEntrega)
            .Must((request, tipo) => ReglasCheckout.EntregaCompatible(request.MetodoPago, tipo))
            .When(x => MetodosPagoPublicacion.Todos.Contains(x.MetodoPago) && TiposEntregaPublicacion.Todos.Contains(x.TipoEntrega))
            .WithMessage(x => x.MetodoPago == MetodosPagoPublicacion.Efectivo
                ? "El pago en efectivo es solo con entrega en persona."
                : "El pago contra entrega es solo con encomienda.");

        RuleFor(x => x.PuntoEncuentro)
            .Must(p => !string.IsNullOrWhiteSpace(p) && p.Trim().Length >= ReglasCheckout.LongitudMinimaPuntoEncuentro)
            .When(x => x.TipoEntrega == TiposEntregaPublicacion.EnPersona)
            .WithMessage("Indica el punto de encuentro.");

        RuleFor(x => x.PuntoEncuentro)
            .Must(p => p!.Trim().Length <= ReglasCheckout.LongitudMaximaPuntoEncuentro)
            .When(x => x.TipoEntrega == TiposEntregaPublicacion.EnPersona && x.PuntoEncuentro is not null)
            .WithMessage($"El punto de encuentro admite hasta {ReglasCheckout.LongitudMaximaPuntoEncuentro} caracteres.");
    }
}
