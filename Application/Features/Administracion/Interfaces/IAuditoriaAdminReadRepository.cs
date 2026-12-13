using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

public interface IAuditoriaAdminReadRepository
{
    /// <summary>Acciones de administradores, más recientes primero.</summary>
    Task<PaginadoResponse<AccionAdminDto>> ListarAsync(FiltroAuditoriaAdmin filtro, CancellationToken cancellationToken = default);
}
