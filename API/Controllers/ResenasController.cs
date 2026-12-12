using Application.Common.DTOs;
using Application.Features.Resenas.DTOs;
using Application.Features.Resenas.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class ResenasController : ControllerBase
{
    /// <summary>
    /// Califica (1 a 5) a la contraparte de un pedido Completado. Solo el comprador o el vendedor del pedido
    /// pueden hacerlo, una vez cada uno. Actualiza el promedio del calificado en la misma transacción.
    /// </summary>
    [HttpPost("pedidos/{id:guid}/resena")]
    [Authorize]
    [ProducesResponseType(typeof(CrearResenaResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CrearResenaResponse>> Calificar(
        [FromRoute] Guid id,
        [FromBody] CrearResenaRequest request,
        [FromServices] ICalificarPedido calificarPedido,
        CancellationToken cancellationToken)
    {
        var resena = await calificarPedido.EjecutarAsync(id, request, cancellationToken);
        return Created($"/api/v1/usuarios/{resena.CalificadoId}/resenas", resena);
    }

    /// <summary>
    /// Reseñas que recibió un usuario, paginadas. "rol" filtra por el papel que tuvo
    /// (Vendedor o Comprador); sin rol devuelve todas.
    /// </summary>
    [HttpGet("usuarios/{id:guid}/resenas")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PaginadoResponse<ResenaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaginadoResponse<ResenaDto>>> Listar(
        [FromRoute] Guid id,
        [FromQuery] ResenasQuery query,
        [FromServices] IListarResenasUsuario listarResenas,
        CancellationToken cancellationToken)
    {
        return Ok(await listarResenas.EjecutarAsync(id, query, cancellationToken));
    }
}
