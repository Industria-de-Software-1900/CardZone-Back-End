using Core.Entities;

namespace Application.Features.Ofertas.Interfaces;

public interface IOfertaRepository
{
    /// <summary>
    /// Conversación con seguimiento y bloqueada (SELECT ... FOR UPDATE) hasta el fin de la transacción:
    /// las acciones sobre sus ofertas se ejecutan una tras otra. Requiere transacción abierta.
    /// </summary>
    Task<Conversacion?> BloquearConversacionAsync(Guid conversacionId, CancellationToken cancellationToken = default);

    /// <summary>Todas las rondas de la conversación, con seguimiento.</summary>
    Task<IReadOnlyList<Oferta>> ListarPorConversacionAsync(Guid conversacionId, CancellationToken cancellationToken = default);

    void Agregar(Oferta oferta);
}
