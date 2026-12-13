using Application.Features.Dispositivos.DTOs;
using Application.Features.Dispositivos.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>HU-14.2: tokens de Firebase de los teléfonos del usuario, para enviarle notificaciones push.</summary>
[ApiController]
[Route("api/v1/dispositivos")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class DispositivosController : ControllerBase
{
    /// <summary>
    /// Registra el token del teléfono (al iniciar sesión y cada vez que Firebase lo renueve).
    /// Repetirlo solo actualiza la fecha; si el token estaba a nombre de otra cuenta, pasa a la actual.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Registrar(
        [FromBody] RegistrarDispositivoRequest request,
        [FromServices] IGestionarDispositivos dispositivos,
        CancellationToken cancellationToken)
    {
        await dispositivos.RegistrarAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>Quita el token del teléfono (por ejemplo, al cerrar sesión). Si no existe o no es del usuario, no hace nada.</summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Quitar(
        [FromBody] QuitarDispositivoRequest request,
        [FromServices] IGestionarDispositivos dispositivos,
        CancellationToken cancellationToken)
    {
        await dispositivos.QuitarAsync(request, cancellationToken);
        return NoContent();
    }
}
