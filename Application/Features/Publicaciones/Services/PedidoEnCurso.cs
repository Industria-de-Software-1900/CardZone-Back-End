using Application.Features.Publicaciones.Interfaces;
using Core.Exceptions;

namespace Application.Features.Publicaciones.Services;

internal static class PedidoEnCurso
{
    public static async Task ValidarSinPedidoAsync(
        IPedidoReadRepository pedidoRepository,
        Guid publicacionId,
        string accion,
        CancellationToken cancellationToken)
    {
        if (await pedidoRepository.TienePedidoEnCursoAsync(publicacionId, cancellationToken))
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.PedidoEnCurso,
                $"No se puede {accion} una publicación con un pedido en curso.");
        }
    }
}
