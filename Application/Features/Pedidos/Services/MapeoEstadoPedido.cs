using Application.Features.Pedidos.DTOs;
using Core.Entities;

namespace Application.Features.Pedidos.Services;

internal static class MapeoEstadoPedido
{
    public static EstadoPedidoResponse ARespuesta(Pedido pedido) =>
        new(pedido.Id, pedido.Estado, pedido.NumeroGuia, pedido.GuiaEnvioUrl, pedido.ActualizadoEn);
}
