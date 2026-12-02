using Application.Features.Verificacion.DTOs;
using Application.Features.Verificacion.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Swashbuckle.AspNetCore.Filters;
using static CardZone.API.Extensions.SwaggerExtensions;

namespace API.Controllers;

[ApiController]
[Route("api/v1/verificacion")]
[Authorize]
public class VerificacionController : ControllerBase
{
    /// <summary>
    /// Consulta el estado actual de verificación de correo y teléfono del usuario autenticado.
    /// </summary>
    [HttpGet("estado")]
    [SwaggerResponseExample(StatusCodes.Status200OK, typeof(EstadoVerificacionResponseExample))]
    [ProducesResponseType(typeof(EstadoVerificacionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<EstadoVerificacionResponse>> ObtenerEstado(
        [FromServices] IVerificarContacto verificarContacto,
        CancellationToken cancellationToken)
    {
        var estado = await verificarContacto.ObtenerEstadoAsync(cancellationToken);
        return Ok(estado);
    }

    /// <summary>
    /// Genera y envía un código OTP de 6 dígitos (vigencia 10 min, máx. 1 reenvío/min) al canal indicado ("correo" o "telefono").
    /// </summary>
    [HttpPost("{canal}/enviar")]
    [SwaggerRequestExample(typeof(EnviarCodigoVerificacionRequest), typeof(EnviarCodigoVerificacionRequestExample))]
    [SwaggerResponseExample(StatusCodes.Status200OK, typeof(EnviarCodigoVerificacionResponseExample))]
    [ProducesResponseType(typeof(EnviarCodigoVerificacionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<EnviarCodigoVerificacionResponse>> EnviarCodigo(
        [FromRoute] string canal,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] EnviarCodigoVerificacionRequest? request,
        [FromServices] IVerificarContacto verificarContacto,
        CancellationToken cancellationToken)
    {
        var resultado = await verificarContacto.EnviarCodigoAsync(canal, request, cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Valida el código de 6 dígitos (máx. 5 intentos) y marca el canal como verificado.
    /// </summary>
    [HttpPost("{canal}/confirmar")]
    [SwaggerRequestExample(typeof(ConfirmarCodigoVerificacionRequest), typeof(ConfirmarCodigoVerificacionRequestExample))]
    [SwaggerResponseExample(StatusCodes.Status200OK, typeof(ConfirmarCodigoVerificacionResponseExample))]
    [ProducesResponseType(typeof(ConfirmarCodigoVerificacionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ConfirmarCodigoVerificacionResponse>> ConfirmarCodigo(
        [FromRoute] string canal,
        [FromBody] ConfirmarCodigoVerificacionRequest request,
        [FromServices] IVerificarContacto verificarContacto,
        CancellationToken cancellationToken)
    {
        var resultado = await verificarContacto.ConfirmarCodigoAsync(canal, request, cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Valida mediante la política ContactoVerificado si el usuario puede publicar o comprar (403 si falta algún canal).
    /// </summary>
    [HttpGet("estado-habilitado")]
    [Authorize(Policy = "ContactoVerificado")]
    [SwaggerResponseExample(StatusCodes.Status200OK, typeof(EstadoHabilitadoResponseExample))]
    [ProducesResponseType(typeof(EstadoHabilitadoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public ActionResult<EstadoHabilitadoResponse> VerificarHabilitacionPublicarYComprar()
    {
        return Ok(new EstadoHabilitadoResponse(
            Habilitado: true,
            Mensaje: "Correo y teléfono verificados. Puedes publicar y comprar en CardZone."));
    }
}