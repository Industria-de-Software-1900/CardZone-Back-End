using Core.Entities;

namespace Application.Features.Administracion.Interfaces;

public interface IDestacadoWriteRepository
{
    /// <summary>Transacción con seguimiento; null si no existe.</summary>
    Task<Transaccion?> ObtenerTransaccionAsync(Guid transaccionId, CancellationToken cancellationToken = default);

    /// <summary>Destacado pagado con esa transacción, con seguimiento; null si no hay.</summary>
    Task<Destacado?> ObtenerPorTransaccionAsync(Guid transaccionId, CancellationToken cancellationToken = default);

    Task<int> ObtenerDiasPaqueteAsync(short paqueteId, CancellationToken cancellationToken = default);

    Task<bool> ExisteActivoAsync(Guid publicacionId, CancellationToken cancellationToken = default);
}
