using Application.Features.Administracion.DTOs;
using Core.Constants;

namespace Application.Features.Administracion.Validators;

public class FiltroPedidosAdminValidator : FiltroPaginadoAdminValidator<FiltroPedidosAdmin>
{
    public FiltroPedidosAdminValidator()
    {
        ValorDe(x => x.Estado, EstadosPedido.Todos, "El estado");
    }
}
