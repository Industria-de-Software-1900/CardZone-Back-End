using Application.Features.Explorar.Interfaces;
using CardZone.Contracts.Explorar;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

[ApiController]
[Route("api/v1/explorar")]
[Produces("application/json")]
public class ExplorarController : ControllerBase
{
    /// <summary>
    /// Portada: secciones Cartas, Videojuegos y Recientes con las 10 publicaciones activas más recientes de cada una.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ExplorarResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExplorarResponse>> Obtener(
        [FromServices] IObtenerExplorar obtenerExplorar,
        CancellationToken cancellationToken)
    {
        var portada = await obtenerExplorar.EjecutarAsync(cancellationToken);
        return Ok(portada);
    }
}
