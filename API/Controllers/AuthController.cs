using Application.Features.Cards.DTOs;
using Application.Features.Cuentas.Interfaces;
using CardZone.API.Extensions;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Filters;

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
}