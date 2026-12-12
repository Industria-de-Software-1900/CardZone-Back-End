using Application.Features.Resenas.DTOs;

namespace Application.Features.Resenas.Interfaces;

public interface ICalificarPedido
{
    Task<CrearResenaResponse> EjecutarAsync(Guid pedidoId, CrearResenaRequest request, CancellationToken cancellationToken = default);
}
