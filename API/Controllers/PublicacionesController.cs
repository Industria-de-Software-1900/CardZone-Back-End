using Application.Common.DTOs;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Verificaciones.DTOs;
using Application.Features.Verificaciones.Interfaces;
using CardZone.API.Filters;
using CardZone.Contracts.Publicaciones;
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

    private const long LimiteSolicitudFotosBytes = 25 * 1024 * 1024;

    /// <summary>
    /// Sube hasta 4 fotos (JPG, PNG o WebP, máx. 5 MB c/u) antes de crear el anuncio.
    /// Se redimensionan a máx. 1600 px de lado y se devuelven sus URLs en el mismo orden.
    /// </summary>
    [HttpPost("fotos")]
    [Authorize(Policy = "ContactoVerificado")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(LimiteSolicitudFotosBytes)]
    [LeerFormularioAntesDelBinding]
    [ProducesResponseType(typeof(FotosSubidasResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<FotosSubidasResponse>> SubirFotos(
        [FromForm] IFormFileCollection archivos,
        [FromServices] ISubirFotosPublicacion subirFotos,
        CancellationToken cancellationToken)
    {
        var streams = new List<Stream>(archivos.Count);
        try
        {
            var subidos = new List<ArchivoSubido>(archivos.Count);
            foreach (var archivo in archivos)
            {
                var stream = archivo.OpenReadStream();
                streams.Add(stream);
                subidos.Add(new ArchivoSubido(stream, archivo.FileName, archivo.ContentType, archivo.Length));
            }

            var response = await subirFotos.EjecutarAsync(subidos, cancellationToken);
            return Ok(response);
        }
        finally
        {
            foreach (var stream in streams)
                await stream.DisposeAsync();
        }
    }

    /// <summary>
    /// Lista las publicaciones del usuario autenticado (sin las eliminadas), filtrando opcionalmente por estado.
    /// </summary>
    [HttpGet("mias")]
    [Authorize]
    [ProducesResponseType(typeof(PaginadoResponse<MiPublicacionResumenDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PaginadoResponse<MiPublicacionResumenDto>>> ListarMias(
        [FromQuery] MisPublicacionesQuery query,
        [FromServices] IListarMisPublicaciones listarMisPublicaciones,
        CancellationToken cancellationToken)
    {
        var resultado = await listarMisPublicaciones.EjecutarAsync(query, cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Detalle completo de un anuncio (fotos, categoría, condición, precio, pagos, entrega y vendedor resumido).
    /// Es público; suma una vista salvo que la consulte su dueño. Eliminado o inexistente responde 404;
    /// pausado solo lo ve su dueño (para el resto también responde 404).
    /// </summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(DetallePublicacionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DetallePublicacionDto>> ObtenerDetalle(
        [FromRoute] Guid id,
        [FromServices] IObtenerDetallePublicacion obtenerDetalle,
        CancellationToken cancellationToken)
    {
        var detalle = await obtenerDetalle.EjecutarAsync(id, cancellationToken);
        return Ok(detalle);
    }

    /// <summary>
    /// Hasta 6 anuncios activos del mismo juego (cartas) o plataforma (videojuegos), sin incluir el actual.
    /// </summary>
    [HttpGet("{id:guid}/similares")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<PublicacionSimilarDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PublicacionSimilarDto>>> ObtenerSimilares(
        [FromRoute] Guid id,
        [FromServices] IObtenerPublicacionesSimilares obtenerSimilares,
        CancellationToken cancellationToken)
    {
        var similares = await obtenerSimilares.EjecutarAsync(id, cancellationToken);
        return Ok(similares);
    }

    /// <summary>
    /// Reemplaza los datos, fotos y precio de una publicación propia. La categoría no se puede cambiar.
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Editar(
        [FromRoute] Guid id,
        [FromBody] EditarPublicacionRequest request,
        [FromServices] IEditarPublicacion editarPublicacion,
        CancellationToken cancellationToken)
    {
        await editarPublicacion.EjecutarAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Pausa una publicación propia activa.
    /// </summary>
    [HttpPost("{id:guid}/pausar")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Pausar(
        [FromRoute] Guid id,
        [FromServices] IPausarPublicacion pausarPublicacion,
        CancellationToken cancellationToken)
    {
        await pausarPublicacion.EjecutarAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Reactiva una publicación propia pausada (respeta el límite del plan Gratis).
    /// </summary>
    [HttpPost("{id:guid}/reactivar")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Reactivar(
        [FromRoute] Guid id,
        [FromServices] IReactivarPublicacion reactivarPublicacion,
        CancellationToken cancellationToken)
    {
        await reactivarPublicacion.EjecutarAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// HU-04.2: el vendedor pide verificar su publicación activa. 409 si ya está verificada o en curso.
    /// </summary>
    [HttpPost("{id:guid}/verificacion")]
    [Authorize]
    [ProducesResponseType(typeof(EstadoVerificacionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EstadoVerificacionDto>> SolicitarVerificacion(
        [FromRoute] Guid id,
        [FromServices] ISolicitarVerificacion solicitarVerificacion,
        CancellationToken cancellationToken)
    {
        var estado = await solicitarVerificacion.EjecutarAsync(id, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, estado);
    }

    /// <summary>
    /// Elimina (borrado lógico) una publicación propia sin pedido en curso.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Eliminar(
        [FromRoute] Guid id,
        [FromServices] IEliminarPublicacion eliminarPublicacion,
        CancellationToken cancellationToken)
    {
        await eliminarPublicacion.EjecutarAsync(id, cancellationToken);
        return NoContent();
    }
}
