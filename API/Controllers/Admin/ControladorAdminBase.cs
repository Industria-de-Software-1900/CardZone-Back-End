using API.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers.Admin;

/// <summary>
/// HU-15.1: base de los controladores de /api/v1/admin. Solo Administrador o Super_Administrador (403 al
/// resto). Toda acción POST, PUT, PATCH o DELETE debe llevar [Auditar] (lo comprueba un test).
/// </summary>
[ApiController]
[Produces("application/json")]
[Authorize(Policy = PoliticasAutorizacion.SoloAdmin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public abstract class ControladorAdminBase : ControllerBase
{
}
