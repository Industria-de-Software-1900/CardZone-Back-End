using Application.Features.Administracion.DTOs;
using Core.Constants;
using Core.Enums;

namespace Application.Features.Administracion.Validators;

public class FiltroUsuariosAdminValidator : FiltroPaginadoAdminValidator<FiltroUsuariosAdmin>
{
    public FiltroUsuariosAdminValidator()
    {
        TextoCorto(x => x.Texto);
        ValorDe(x => x.Rol, RolesUsuario.Todos, "El rol");
        ValorDe(x => x.Plan, Enum.GetNames<PlanUsuario>(), "El plan");
    }
}
