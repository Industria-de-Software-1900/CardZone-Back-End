using Application.Features.Pedidos.DTOs;
using Core.Entities;
using FluentValidation;

namespace Application.Features.Pedidos.Validators;

public class EnviarPedidoRequestValidator : AbstractValidator<EnviarPedidoRequest>
{
    public EnviarPedidoRequestValidator()
    {
        RuleFor(x => x.NumeroGuia)
            .MaximumLength(Pedido.LongitudMaximaNumeroGuia)
            .WithMessage($"El número de guía admite hasta {Pedido.LongitudMaximaNumeroGuia} caracteres.");

        RuleFor(x => x.GuiaEnvioUrl)
            .MaximumLength(Pedido.LongitudMaximaGuiaUrl)
            .WithMessage($"El enlace de la guía admite hasta {Pedido.LongitudMaximaGuiaUrl} caracteres.")
            .Must(EsUrlWeb)
            .When(x => !string.IsNullOrWhiteSpace(x.GuiaEnvioUrl))
            .WithMessage("El enlace de la guía debe ser una dirección http o https.");
    }

    private static bool EsUrlWeb(string? url) =>
        Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
