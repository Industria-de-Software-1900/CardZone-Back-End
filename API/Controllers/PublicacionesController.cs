using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

[ApiController]
[Route("api/v1/publicaciones")]
[Produces("application/json")]
public class PublicacionesController : ControllerBase
{
    private readonly ICrearPublicacion _crearPublicacion;

    public PublicacionesController(ICrearPublicacion crearPublicacion)
    {
        _crearPublicacion = crearPublicacion;
    }

    /// <summary>
    /// Crea la publicación completa (datos, detalle de la categoría y fotos) en una sola transacción.
    /// Si el usuario es Comprador, se le agrega el rol Vendedor.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "ContactoVerificado")]
    [ProducesResponseType(typeof(CrearPublicacionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<CrearPublicacionResponse>> Crear(
        [FromBody] CrearPublicacionRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _crearPublicacion.EjecutarAsync(request, cancellationToken);
        return Created($"/api/v1/publicaciones/{response.Id}", response);
    }
}
