using Application.Features.Administracion.DTOs;
using Core.Constants;

namespace Application.Features.Administracion.Validators;

public class FiltroPublicacionesAdminValidator : FiltroPaginadoAdminValidator<FiltroPublicacionesAdmin>
{
    public FiltroPublicacionesAdminValidator()
    {
        TextoCorto(x => x.Texto);
        ValorDe(x => x.Estado, EstadosPublicacion.Todos, "El estado");
    }
}
