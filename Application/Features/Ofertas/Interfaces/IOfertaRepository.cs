using Application.Features.Ofertas.DTOs;
using Core.Entities;

namespace Application.Features.Ofertas.Interfaces;

public interface IOfertaRepository
{
    Task<PublicacionParaOferta?> ObtenerPublicacionAsync(Guid publicacionId, CancellationToken cancellationToken = default);

    Task<Conversacion?> ObtenerConversacionAsync(Guid conversacionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Devuelve la conversación del comprador en la publicación y la crea si no existe. Resiste dos llamadas
    /// simultáneas (INSERT ... ON CONFLICT DO NOTHING). Requiere transacción abierta.
    /// </summary>
    Task<Conversacion> AbrirConversacionAsync(Conversacion nueva, CancellationToken cancellationToken = default);

    /// <summary>
    /// Bloquea la conversación hasta el fin de la transacción (SELECT ... FOR UPDATE): las operaciones sobre
    /// sus ofertas se ejecutan una tras otra. Requiere transacción abierta.
    /// </summary>
    Task BloquearConversacionAsync(Guid conversacionId, CancellationToken cancellationToken = default);

    /// <summary>Ofertas de la conversación, con seguimiento.</summary>
    Task<IReadOnlyList<Oferta>> ListarDeConversacionAsync(Guid conversacionId, CancellationToken cancellationToken = default);

    /// <summary>Conversación de la oferta, sin cargar la oferta (se lee después del bloqueo); null si no existe.</summary>
    Task<Guid?> ObtenerConversacionIdDeOfertaAsync(Guid ofertaId, CancellationToken cancellationToken = default);

    void Agregar(Oferta oferta);

    /// <summary>Pedido creado al aceptar cada oferta (pedido.oferta_id), solo para las que tienen uno.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> ObtenerPedidosDeOfertasAsync(
        IReadOnlyCollection<Guid> ofertaIds, CancellationToken cancellationToken = default);

    /// <summary>Ofertas Pendiente creadas antes del límite (usa ix_oferta_pendiente), con seguimiento.</summary>
    Task<IReadOnlyList<Oferta>> ListarPendientesAntesDeAsync(
        DateTimeOffset limite, int maximo, CancellationToken cancellationToken = default);
}
