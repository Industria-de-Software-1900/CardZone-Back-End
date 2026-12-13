using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers.Admin;

/// <summary>HU-15.1: publicaciones filtradas por texto, estado, vendedor y fecha.</summary>
[Route("api/v1/admin/publicaciones")]
public class AdminPublicacionesController : ControladorAdminBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PaginadoResponse<PublicacionAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginadoResponse<PublicacionAdminDto>>> Listar(
        [FromQuery] FiltroPublicacionesAdmin filtro,
        [FromServices] IListarPublicacionesAdmin listar,
        CancellationToken cancellationToken)
    {
        return Ok(await listar.EjecutarAsync(filtro, cancellationToken));
    }
}
