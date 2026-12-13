using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers.Admin;

/// <summary>HU-15.1: pedidos filtrados por estado, usuario (comprador o vendedor) y fecha.</summary>
[Route("api/v1/admin/pedidos")]
public class AdminPedidosController : ControladorAdminBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PaginadoResponse<PedidoAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginadoResponse<PedidoAdminDto>>> Listar(
        [FromQuery] FiltroPedidosAdmin filtro,
        [FromServices] IListarPedidosAdmin listar,
        CancellationToken cancellationToken)
    {
        return Ok(await listar.EjecutarAsync(filtro, cancellationToken));
    }
}
