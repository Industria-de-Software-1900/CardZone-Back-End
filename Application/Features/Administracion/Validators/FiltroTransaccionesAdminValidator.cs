using Application.Features.Administracion.DTOs;
using Core.Constants;

namespace Application.Features.Administracion.Validators;

public class FiltroTransaccionesAdminValidator : FiltroPaginadoAdminValidator<FiltroTransaccionesAdmin>
{
    public FiltroTransaccionesAdminValidator()
    {
        ValorDe(x => x.Concepto, EstadosTransaccion.Conceptos, "El concepto");
        ValorDe(x => x.Estado, EstadosTransaccion.Todos, "El estado");
    }
}
