using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

public interface IUsuariosAdminReadRepository
{
    /// <summary>Usuarios con sus roles, más recientes primero.</summary>
    Task<PaginadoResponse<UsuarioAdminDto>> ListarAsync(FiltroUsuariosAdmin filtro, CancellationToken cancellationToken = default);
}
