using Application.Common.DTOs;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CardZone.API.Controllers;

/// <summary>
/// HU-05.1: checkout. HU-05.2: transiciones del pedido. El pago por comprobante vive en PagosController (HU-10.1).
/// Una transición inválida responde 422 TRANSICION_INVALIDA.
/// </summary>
[ApiController]
[Route("api/v1/pedidos")]
[Produces("application/json")]
public class PedidosController : ControllerBase
{
    /// <summary>
    /// HU-05.3: compras (rol=comprador) o ventas (rol=vendedor) del usuario, del más reciente al más antiguo.
    /// Cada fila trae foto, título, total, estado y la otra parte.
    /// </summary>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(PaginadoResponse<PedidoResumenDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PaginadoResponse<PedidoResumenDto>>> Listar(
        [FromQuery] ListarPedidosQuery query,
        [FromServices] IListarPedidos listar,
        CancellationToken cancellationToken)
    {
        return Ok(await listar.EjecutarAsync(query, cancellationToken));
    }

    /// <summary>
    /// Compra al precio publicado. Valida que el vendedor acepte el método de pago y la entrega, reserva la
    /// publicación (EnNegociacion) y calcula el total. Si otra persona la compró antes, responde 409.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "ContactoVerificado")]
    [ProducesResponseType(typeof(PedidoCreadoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PedidoCreadoResponse>> Crear(
        [FromBody] CrearPedidoRequest request,
        [FromServices] ICrearPedido crearPedido,
        CancellationToken cancellationToken)
    {
        var response = await crearPedido.EjecutarAsync(request, cancellationToken);
        return Created($"/api/v1/pedidos/{response.Id}/pago", response);
    }

    /// <summary>
    /// Vendedor: Pagado → Enviado (encomienda, numeroGuia obligatorio) o EnPuntoEntrega (en persona).
    /// Con efectivo o contra entrega también sale desde Pendiente, porque se paga al entregar.
    /// </summary>
    [HttpPost("{id:guid}/enviar")]
    [Authorize]
    [ProducesResponseType(typeof(EstadoPedidoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<EstadoPedidoResponse>> Enviar(
        [FromRoute] Guid id,
        [FromBody] EnviarPedidoRequest request,
        [FromServices] IEnviarPedido enviar,
        CancellationToken cancellationToken)
    {
        return Ok(await enviar.EjecutarAsync(id, request, cancellationToken));
    }

    /// <summary>Comprador: confirma que lo recibió. El pedido queda Completado y la publicación Vendida.</summary>
    [HttpPost("{id:guid}/recibido")]
    [Authorize]
    [ProducesResponseType(typeof(EstadoPedidoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<EstadoPedidoResponse>> ConfirmarRecibido(
        [FromRoute] Guid id,
        [FromServices] IConfirmarRecibidoPedido confirmar,
        CancellationToken cancellationToken)
    {
        return Ok(await confirmar.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>Comprador o vendedor, desde Pendiente o Pagado. La publicación vuelve a estar a la venta.</summary>
    [HttpPost("{id:guid}/cancelar")]
    [Authorize]
    [ProducesResponseType(typeof(EstadoPedidoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<EstadoPedidoResponse>> Cancelar(
        [FromRoute] Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CancelarPedidoRequest? request,
        [FromServices] ICancelarPedido cancelar,
        CancellationToken cancellationToken)
    {
        return Ok(await cancelar.EjecutarAsync(id, request ?? new CancelarPedidoRequest(null), cancellationToken));
    }
}
