using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

public interface ITransaccionesAdminReadRepository
{
    /// <summary>Transacciones con quien paga, más recientes primero.</summary>
    Task<PaginadoResponse<TransaccionAdminDto>> ListarAsync(FiltroTransaccionesAdmin filtro, CancellationToken cancellationToken = default);
}
