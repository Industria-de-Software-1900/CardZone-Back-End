using Application.Features.Cards.DTOs;
using Application.Features.Cuentas.DTOs;
using Application.Features.Cuentas.Interfaces;
using Application.Features.Cuentas.Services;
using CardZone.API.Extensions;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Filters;
using static CardZone.API.Extensions.SwaggerExtensions;

namespace CardZone.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IRegistrarUsuario _registrarUsuario;

    public AuthController(IRegistrarUsuario registrarUsuario)
    {
        _registrarUsuario = registrarUsuario;
    }

    /// <summary>
    /// Crea una nueva cuenta de usuario con rol Comprador y envía código de verificación por correo.
    /// </summary>
    [HttpPost("registro")]
    [SwaggerRequestExample(typeof(RegistroRequest), typeof(RegistroRequestExample))]
    [ProducesResponseType(typeof(RegistroResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistroResponse>> Registro(
        [FromBody] RegistroRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _registrarUsuario.EjecutarAsync(request, cancellationToken);
        return Created($"/api/v1/usuarios/{response.Id}", response);
    }

    [HttpPost("login")]
    [SwaggerRequestExample(typeof(LoginRequest), typeof(LoginRequestExample))]
    [ProducesResponseType(typeof(AuthTokensResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthTokensResponse>> Login(
        [FromBody] LoginRequest request,
        [FromServices] IIniciarSesion iniciarSesion,
        CancellationToken cancellationToken)
    {
        var userAgent = Request.Headers.UserAgent.ToString();
        var response = await iniciarSesion.EjecutarAsync(request, userAgent, cancellationToken);
        return Ok(response);
    }

    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthTokensResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthTokensResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        [FromServices] IRefrescarToken refrescarToken,
        CancellationToken cancellationToken)
    {
        var userAgent = Request.Headers.UserAgent.ToString();
        var response = await refrescarToken.EjecutarAsync(request, userAgent, cancellationToken);
        return Ok(response);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshTokenRequest request,
        [FromServices] ICerrarSesion cerrarSesion,
        CancellationToken cancellationToken)
    {
        await cerrarSesion.EjecutarAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("recuperar")]
    [SwaggerRequestExample(typeof(RecuperarContrasenaRequest), typeof(RecuperarContrasenaRequestExample))]
    [ProducesResponseType(typeof(MensajeOperacionResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MensajeOperacionResponse>> Recuperar(
        [FromBody] RecuperarContrasenaRequest request,
        [FromServices] ISolicitarRecuperacionContrasena solicitarRecuperacion,
        CancellationToken cancellationToken)
    {
        await solicitarRecuperacion.EjecutarAsync(request, cancellationToken);
        return Accepted(new MensajeOperacionResponse(
            "Si el correo electrónico está registrado, recibirás un enlace para restablecer tu contraseña."));
    }

    [HttpPost("restablecer")]
    [SwaggerRequestExample(typeof(RestablecerContrasenaRequest), typeof(RestablecerContrasenaRequestExample))]
    [ProducesResponseType(typeof(MensajeOperacionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MensajeOperacionResponse>> Restablecer(
        [FromBody] RestablecerContrasenaRequest request,
        [FromServices] IRestablecerContrasena restablecerContrasena,
        CancellationToken cancellationToken)
    {
        await restablecerContrasena.EjecutarAsync(request, cancellationToken);
        return Ok(new MensajeOperacionResponse(
            "Contraseña restablecida correctamente. Ya puedes iniciar sesión con tu nueva contraseña."));
    }

}