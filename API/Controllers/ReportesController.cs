using Application.Features.Reportes.DTOs;
using Application.Features.Reportes.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>
/// HU-08.2: reportes de estafas y contenido indebido. Quedan Pendientes hasta que moderación
/// los resuelva (cola de HU-15.2).
/// </summary>
[ApiController]
[Route("api/v1/reportes")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class ReportesController : ControllerBase
{
    /// <summary>
    /// Reporta un usuario o una publicación (<c>tipoObjetivo</c>: Usuario o Publicacion) por un motivo
    /// (Estafa, ArticuloFalso, PerfilFalso o Inapropiado), con un comentario opcional de hasta 500 caracteres.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ReporteCreadoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReporteCreadoDto>> Crear(
        [FromBody] CrearReporteRequest request,
        [FromServices] ICrearReporte crearReporte,
        CancellationToken cancellationToken)
    {
        var reporte = await crearReporte.EjecutarAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, reporte);
    }
}
