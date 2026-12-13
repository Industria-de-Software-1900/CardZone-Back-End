using Application.Features.Alertas.DTOs;
using Application.Features.Alertas.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>
/// HU-03.4: alertas de búsqueda. Cuando se publica o reactiva un anuncio que coincide, el usuario recibe una
/// notificación de tipo AlertaBusqueda (puede apagarla en sus preferencias).
/// </summary>
[ApiController]
[Route("api/v1/alertas")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class AlertasController : ControllerBase
{
    /// <summary>Alertas del usuario, de la más reciente a la más antigua.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AlertaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AlertaDto>>> Listar(
        [FromServices] IListarAlertas listarAlertas,
        CancellationToken cancellationToken)
    {
        return Ok(await listarAlertas.EjecutarAsync(cancellationToken));
    }

    /// <summary>Crea una alerta activa (máximo 10 activas). Categoria es el código; Condicion, códigos de su guía.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(AlertaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AlertaDto>> Crear(
        [FromBody] CrearAlertaRequest request,
        [FromServices] ICrearAlerta crearAlerta,
        CancellationToken cancellationToken)
    {
        var alerta = await crearAlerta.EjecutarAsync(request, cancellationToken);
        return Created($"/api/v1/alertas/{alerta.Id}", alerta);
    }

    /// <summary>Activa o pausa la alerta. Activarla respeta el máximo de 10 activas.</summary>
    [HttpPatch("{id:guid}")]
    [ProducesResponseType(typeof(AlertaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AlertaDto>> CambiarEstado(
        [FromRoute] Guid id,
        [FromBody] CambiarEstadoAlertaRequest request,
        [FromServices] ICambiarEstadoAlerta cambiarEstado,
        CancellationToken cancellationToken)
    {
        return Ok(await cambiarEstado.EjecutarAsync(id, request, cancellationToken));
    }

    /// <summary>Borra la alerta.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(
        [FromRoute] Guid id,
        [FromServices] IEliminarAlerta eliminarAlerta,
        CancellationToken cancellationToken)
    {
        await eliminarAlerta.EjecutarAsync(id, cancellationToken);
        return NoContent();
    }
}
