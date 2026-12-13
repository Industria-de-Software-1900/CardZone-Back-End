using Application.Common.DTOs;
using Application.Features.Deseos.DTOs;
using Application.Features.Deseos.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>HU-03.4: lista de deseos del usuario autenticado (se guarda en el servidor, no en el teléfono).</summary>
[ApiController]
[Route("api/v1/deseos")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class DeseosController : ControllerBase
{
    /// <summary>Deseos del más reciente al más antiguo. Disponible = false si la publicación ya no está Activa.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PaginadoResponse<DeseoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginadoResponse<DeseoDto>>> Listar(
        [FromQuery] ListarDeseosQuery query,
        [FromServices] IListarDeseos listarDeseos,
        CancellationToken cancellationToken)
    {
        return Ok(await listarDeseos.EjecutarAsync(query, cancellationToken));
    }

    /// <summary>Agrega la publicación a la lista de deseos. Repetirlo no falla.</summary>
    [HttpPut("{publicacionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Agregar(
        [FromRoute] Guid publicacionId,
        [FromServices] IAgregarDeseo agregarDeseo,
        CancellationToken cancellationToken)
    {
        await agregarDeseo.EjecutarAsync(publicacionId, cancellationToken);
        return NoContent();
    }

    /// <summary>Quita la publicación de la lista de deseos. Si no estaba, no falla.</summary>
    [HttpDelete("{publicacionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Quitar(
        [FromRoute] Guid publicacionId,
        [FromServices] IQuitarDeseo quitarDeseo,
        CancellationToken cancellationToken)
    {
        await quitarDeseo.EjecutarAsync(publicacionId, cancellationToken);
        return NoContent();
    }
}
