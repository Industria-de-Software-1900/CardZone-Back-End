using Application.Features.Bloqueos.DTOs;
using Application.Features.Bloqueos.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>
/// HU-07.3: bloqueos entre usuarios. Con un bloqueo en cualquier dirección ninguno puede escribirle al otro
/// ni abrir conversaciones nuevas (422 USUARIO_BLOQUEADO); el historial se sigue viendo.
/// </summary>
[ApiController]
[Route("api/v1/bloqueos")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class BloqueosController : ControllerBase
{
    /// <summary>Personas que bloqueaste, la más reciente primero.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UsuarioBloqueadoDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UsuarioBloqueadoDto>>> Listar(
        [FromServices] IListarBloqueos listarBloqueos,
        CancellationToken cancellationToken)
    {
        return Ok(await listarBloqueos.EjecutarAsync(cancellationToken));
    }

    /// <summary>Bloquea a un usuario. Repetirlo no falla.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Bloquear(
        [FromBody] BloquearUsuarioRequest request,
        [FromServices] IBloquearUsuario bloquearUsuario,
        CancellationToken cancellationToken)
    {
        await bloquearUsuario.EjecutarAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>Quita el bloqueo. Si no estaba bloqueado, no falla.</summary>
    [HttpDelete("{usuarioId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Desbloquear(
        [FromRoute] Guid usuarioId,
        [FromServices] IDesbloquearUsuario desbloquearUsuario,
        CancellationToken cancellationToken)
    {
        await desbloquearUsuario.EjecutarAsync(usuarioId, cancellationToken);
        return NoContent();
    }
}
