using Application.Common.DTOs;
using Application.Features.Resenas.DTOs;
using Core.Entities;

namespace Application.Features.Resenas.Interfaces;

public interface IResenaRepository
{
    /// <summary>Pedido sin seguimiento; null si no existe.</summary>
    Task<Pedido?> ObtenerPedidoAsync(Guid pedidoId, CancellationToken cancellationToken = default);

    Task<bool> ExisteAsync(Guid pedidoId, Guid autorId, CancellationToken cancellationToken = default);

    void Agregar(Resena resena);

    Task<bool> ExisteUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Reseñas recibidas por el usuario, las más recientes primero; rol null = todas.</summary>
    Task<PaginadoResponse<ResenaDto>> ListarRecibidasAsync(
        Guid usuarioId, ResenasQuery query, CancellationToken cancellationToken = default);
}
