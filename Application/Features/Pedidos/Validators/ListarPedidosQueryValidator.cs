using Application.Features.Pedidos.DTOs;
using Core.Constants;
using FluentValidation;

namespace Application.Features.Pedidos.Validators;

public class ListarPedidosQueryValidator : AbstractValidator<ListarPedidosQuery>
{
    public const int TamanoMaximo = 50;

    public ListarPedidosQueryValidator()
    {
        RuleFor(x => x.Rol)
            .Must(r => RolPedido.Todos.Contains(r ?? string.Empty, StringComparer.OrdinalIgnoreCase))
            .WithMessage("El rol debe ser comprador o vendedor.");

        RuleFor(x => x.Estado)
            .Must(e => e is null || EstadosPedido.Todos.Contains(e))
            .WithMessage($"El estado debe ser uno de: {string.Join(", ", EstadosPedido.Todos)}.");

        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1).WithMessage("La página debe ser 1 o mayor.");

        RuleFor(x => x.TamanoPagina)
            .InclusiveBetween(1, TamanoMaximo)
            .WithMessage($"El tamaño de página debe estar entre 1 y {TamanoMaximo}.");
    }
}
