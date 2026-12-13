using Application.Features.Usuarios.DTOs;
using Application.Features.Usuarios.Interfaces;
using CardZone.API.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Filters;
using static CardZone.API.Extensions.SwaggerExtensions;

namespace API.Controllers;

[ApiController]
[Route("api/v1/usuarios")]
public class UsuariosController : ControllerBase
{
    // La foto puede pesar hasta 5 MB; el margen cubre los encabezados multipart para que el validador dé el error.
    private const long LimiteSolicitudFotoBytes = 6 * 1024 * 1024;

    /// <summary>
    /// Obtiene el perfil público y los anuncios activos de un usuario (sin datos privados).
    /// </summary>
    [HttpGet("{id:guid}/perfil")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PerfilPublicoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PerfilPublicoResponse>> ObtenerPerfilPublico(
        [FromRoute] Guid id,
        [FromServices] IObtenerPerfilPublico obtenerPerfilPublico,
        CancellationToken cancellationToken)
    {
        var perfil = await obtenerPerfilPublico.EjecutarAsync(id, cancellationToken);
        return Ok(perfil);
    }

    /// <summary>
    /// Devuelve la cuenta del usuario autenticado con su plan y las publicaciones activas que le quedan (null = sin límite).
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(MiCuentaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MiCuentaResponse>> ObtenerMiCuenta(
        [FromServices] IObtenerMiCuenta obtenerMiCuenta,
        CancellationToken cancellationToken)
    {
        var cuenta = await obtenerMiCuenta.EjecutarAsync(cancellationToken);
        return Ok(cuenta);
    }

    /// <summary>
    /// Edita los datos públicos del perfil del usuario autenticado.
    /// </summary>
    [HttpPut("me")]
    [Authorize]
    [SwaggerRequestExample(typeof(ActualizarPerfilRequest), typeof(ActualizarPerfilRequestExample))]
    [ProducesResponseType(typeof(PerfilPublicoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PerfilPublicoResponse>> ActualizarMiPerfil(
        [FromBody] ActualizarPerfilRequest request,
        [FromServices] IActualizarPerfilPropio actualizarPerfilPropio,
        CancellationToken cancellationToken)
    {
        var perfilActualizado = await actualizarPerfilPropio.EjecutarAsync(request, cancellationToken);
        return Ok(perfilActualizado);
    }

    /// <summary>
    /// Sube o reemplaza la foto de perfil del usuario autenticado (JPG, PNG o WebP hasta 5 MB).
    /// </summary>
    [HttpPost("me/foto")]
    [Authorize]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(LimiteSolicitudFotoBytes)]
    [LeerFormularioAntesDelBinding] // Sin esto Kestrel devuelve 400 genérico en vez de 413 al pasar el límite.
    [ProducesResponseType(typeof(ActualizarFotoPerfilResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ActualizarFotoPerfilResponse>> ActualizarMiFoto(
        IFormFile? archivo,
        [FromServices] IActualizarFotoPerfil actualizarFotoPerfil,
        CancellationToken cancellationToken)
    {
        if (archivo is null)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Archivo requerido",
                Detail = "Debes adjuntar un archivo de imagen en el campo 'archivo'.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        await using var stream = archivo.OpenReadStream();
        var resultado = await actualizarFotoPerfil.EjecutarAsync(
            stream,
            archivo.FileName,
            archivo.ContentType,
            archivo.Length,
            cancellationToken);

        return Ok(resultado);
    }
}