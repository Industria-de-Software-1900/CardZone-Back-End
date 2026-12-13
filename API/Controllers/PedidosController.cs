using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>HU-05.1: checkout. El pago y el seguimiento del pedido viven en PagosController (HU-10.1).</summary>
[ApiController]
[Route("api/v1/pedidos")]
[Produces("application/json")]
public class PedidosController : ControllerBase
{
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
}
