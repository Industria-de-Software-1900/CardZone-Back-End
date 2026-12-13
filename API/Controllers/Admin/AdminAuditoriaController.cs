using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers.Admin;

/// <summary>HU-15.1: acciones de administradores filtradas por admin y fecha.</summary>
[Route("api/v1/admin/auditoria")]
public class AdminAuditoriaController : ControladorAdminBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PaginadoResponse<AccionAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginadoResponse<AccionAdminDto>>> Listar(
        [FromQuery] FiltroAuditoriaAdmin filtro,
        [FromServices] IListarAuditoriaAdmin listar,
        CancellationToken cancellationToken)
    {
        return Ok(await listar.EjecutarAsync(filtro, cancellationToken));
    }
}
