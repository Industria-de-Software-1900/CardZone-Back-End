using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers.Admin;

/// <summary>HU-15.1: usuarios filtrados por texto, rol, plan y fecha de registro.</summary>
[Route("api/v1/admin/usuarios")]
public class AdminUsuariosController : ControladorAdminBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PaginadoResponse<UsuarioAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginadoResponse<UsuarioAdminDto>>> Listar(
        [FromQuery] FiltroUsuariosAdmin filtro,
        [FromServices] IListarUsuariosAdmin listar,
        CancellationToken cancellationToken)
    {
        return Ok(await listar.EjecutarAsync(filtro, cancellationToken));
    }
}
