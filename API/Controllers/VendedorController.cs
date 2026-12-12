using Application.Features.Vendedor.Interfaces;
using CardZone.Contracts.Vendedor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>EP-10: panel del vendedor autenticado.</summary>
[ApiController]
[Route("api/v1/vendedor")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class VendedorController : ControllerBase
{
    /// <summary>
    /// HU-10.2: ventas del mes en hora de Honduras (cantidad y monto HNL), pedidos por cobrar
    /// y acciones pendientes (comprobantes por confirmar, pedidos por enviar, ofertas sin responder).
    /// </summary>
    [HttpGet("resumen")]
    [ProducesResponseType(typeof(ResumenVendedorResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ResumenVendedorResponse>> ObtenerResumen(
        [FromServices] IObtenerResumenVendedor obtenerResumen,
        CancellationToken cancellationToken)
    {
        return Ok(await obtenerResumen.EjecutarAsync(cancellationToken));
    }
}
