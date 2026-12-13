using Application.Common.DTOs;
using Application.Features.Verificaciones.DTOs;
using Application.Features.Verificaciones.Interfaces;
using API.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>
/// HU-04.2: cola y revisión de las solicitudes de verificación (solo rol Verificador).
/// El vendedor las crea con POST /api/v1/publicaciones/{id}/verificacion.
/// </summary>
[ApiController]
[Route("api/v1/verificaciones")]
[Produces("application/json")]
[Authorize(Policy = PoliticasAutorizacion.Verificador)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class VerificacionesController : ControllerBase
{
    /// <summary>Solicitudes pendientes y las que el verificador tiene en revisión, de la más antigua a la más nueva.</summary>
    [HttpGet("pendientes")]
    [ProducesResponseType(typeof(PaginadoResponse<VerificacionPendienteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginadoResponse<VerificacionPendienteDto>>> ListarPendientes(
        [FromQuery] ListarVerificacionesPendientesQuery query,
        [FromServices] IListarVerificacionesPendientes listarPendientes,
        CancellationToken cancellationToken)
    {
        return Ok(await listarPendientes.EjecutarAsync(query, cancellationToken));
    }

    /// <summary>Detalle con todas las fotos. Al abrirla, la solicitud queda EnRevision y asignada al verificador.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DetalleVerificacionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DetalleVerificacionDto>> Obtener(
        [FromRoute] Guid id,
        [FromServices] IObtenerDetalleVerificacion obtenerDetalle,
        CancellationToken cancellationToken)
    {
        return Ok(await obtenerDetalle.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>
    /// Registra el resultado: auténtico con su condición verificada, o rechazado con el motivo (mínimo 10 caracteres).
    /// </summary>
    [HttpPost("{id:guid}/reporte")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarReporte(
        [FromRoute] Guid id,
        [FromBody] RegistrarReporteRequest request,
        [FromServices] IRegistrarReporteVerificacion registrarReporte,
        CancellationToken cancellationToken)
    {
        await registrarReporte.EjecutarAsync(id, request, cancellationToken);
        return NoContent();
    }
}
