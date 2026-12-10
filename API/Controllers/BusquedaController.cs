using Application.Common.DTOs;
using Application.Features.Busqueda.DTOs;
using Application.Features.Busqueda.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

[ApiController]
[Route("api/v1/publicaciones")]
[Produces("application/json")]
public class BusquedaController : ControllerBase
{
    /// <summary>
    /// Busca anuncios visibles por texto (sin acentos) combinando filtros con AND.
    /// Orden: relevancia (por defecto; sin q equivale a fecha), precio_asc, precio_desc, fecha o reputacion.
    /// </summary>
    [HttpGet("buscar")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PaginadoResponse<ResultadoBusquedaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginadoResponse<ResultadoBusquedaDto>>> Buscar(
        [FromQuery] BuscarPublicacionesQuery query,
        [FromServices] IBuscarPublicaciones buscarPublicaciones,
        CancellationToken cancellationToken)
    {
        var resultado = await buscarPublicaciones.EjecutarAsync(query, cancellationToken);
        return Ok(resultado);
    }
}
