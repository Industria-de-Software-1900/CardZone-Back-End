using Application.Common.DTOs;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>
/// HU-14.1: bandeja de notificaciones del usuario autenticado y sus preferencias por canal.
/// El aviso en vivo llega por SignalR en /hubs/notificaciones (evento NotificacionRecibida).
/// </summary>
[ApiController]
[Route("api/v1/notificaciones")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class NotificacionesController : ControllerBase
{
    /// <summary>Notificaciones más recientes primero (paginado; soloNoLeidas filtra las pendientes).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PaginadoResponse<NotificacionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginadoResponse<NotificacionDto>>> Listar(
        [FromQuery] ListarNotificacionesQuery query,
        [FromServices] IListarNotificaciones listar,
        CancellationToken cancellationToken)
    {
        return Ok(await listar.EjecutarAsync(query, cancellationToken));
    }

    /// <summary>Contador de no leídas (para el badge).</summary>
    [HttpGet("no-leidas")]
    [ProducesResponseType(typeof(ContadorNoLeidasResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ContadorNoLeidasResponse>> ContarNoLeidas(
        [FromServices] IContarNotificacionesNoLeidas contar,
        CancellationToken cancellationToken)
    {
        return Ok(await contar.EjecutarAsync(cancellationToken));
    }

    /// <summary>Marca una notificación como leída (idempotente).</summary>
    [HttpPost("{id:guid}/leida")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarcarLeida(
        [FromRoute] Guid id,
        [FromServices] IMarcarNotificacionLeida marcarLeida,
        CancellationToken cancellationToken)
    {
        await marcarLeida.EjecutarAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Marca como leídas todas las notificaciones del usuario.</summary>
    [HttpPost("leer-todas")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LeerTodas(
        [FromServices] IMarcarTodasNotificacionesLeidas leerTodas,
        CancellationToken cancellationToken)
    {
        await leerTodas.EjecutarAsync(cancellationToken);
        return NoContent();
    }

    /// <summary>Cada tipo de aviso con sus canales (App, Correo, Push). Los obligatorios vienen siempre activos.</summary>
    [HttpGet("preferencias")]
    [ProducesResponseType(typeof(IReadOnlyList<PreferenciaNotificacionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PreferenciaNotificacionDto>>> ObtenerPreferencias(
        [FromServices] IObtenerPreferenciasNotificacion obtener,
        CancellationToken cancellationToken)
    {
        return Ok(await obtener.EjecutarAsync(cancellationToken));
    }

    /// <summary>
    /// Cambia los canales de los tipos enviados (los demás no cambian). Desactivar un aviso de pagos
    /// o seguridad responde 422 con código PREFERENCIA_OBLIGATORIA.
    /// </summary>
    [HttpPut("preferencias")]
    [ProducesResponseType(typeof(IReadOnlyList<PreferenciaNotificacionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IReadOnlyList<PreferenciaNotificacionDto>>> ActualizarPreferencias(
        [FromBody] ActualizarPreferenciasRequest request,
        [FromServices] IActualizarPreferenciasNotificacion actualizar,
        CancellationToken cancellationToken)
    {
        return Ok(await actualizar.EjecutarAsync(request, cancellationToken));
    }
}
