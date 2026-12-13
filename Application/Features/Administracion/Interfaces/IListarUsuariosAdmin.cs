using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

public interface IListarUsuariosAdmin
{
    Task<PaginadoResponse<UsuarioAdminDto>> EjecutarAsync(FiltroUsuariosAdmin filtro, CancellationToken cancellationToken = default);
}
