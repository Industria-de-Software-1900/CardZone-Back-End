using API.Authorization;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using CardZone.Contracts.Administracion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>HU-15.5: precios configurables (destacados, planes). Solo administradores.</summary>
[ApiController]
[Route("api/v1/admin/precios")]
[Produces("application/json")]
[Authorize(Policy = PoliticasAutorizacion.Administrador)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class AdminPreciosController : ControllerBase
{
    /// <summary>Precio vigente e historial de cada clave (los programados a futuro se marcan como tales).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PreciosResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PreciosResponse>> Listar(
        [FromServices] IListarPrecios listarPrecios,
        CancellationToken cancellationToken)
    {
        return Ok(await listarPrecios.EjecutarAsync(cancellationToken));
    }

    /// <summary>
    /// Crea el nuevo valor de una clave existente (queda en el historial y se audita).
    /// Sin vigenteDesde aplica al instante; con fecha futura queda programado.
    /// </summary>
    [HttpPut("{clave}")]
    [ProducesResponseType(typeof(PrecioActualizadoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PrecioActualizadoResponse>> Actualizar(
        [FromRoute] string clave,
        [FromBody] ActualizarPrecioRequest request,
        [FromServices] IActualizarPrecio actualizarPrecio,
        CancellationToken cancellationToken)
    {
        var response = await actualizarPrecio.EjecutarAsync(clave, request, cancellationToken);
        return Created("/api/v1/admin/precios", response);
    }
}
