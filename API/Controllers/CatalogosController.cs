using System;
using Application.Features.Catalogos.DTOs;
using CardZone.Application.Features.Catalogos.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

[ApiController]
[Route("api/v1/catalogos")]
[Produces("application/json")]
public class CatalogosController : ControllerBase
{
    private readonly ICatalogoCiudadesService _catalogoCiudades;

    public CatalogosController(ICatalogoCiudadesService catalogoCiudades)
    {
        _catalogoCiudades = catalogoCiudades;
    }

    /// <summary>
    /// Obtiene el listado de ciudades disponibles en Honduras.
    /// </summary>
    [HttpGet("ciudades")]
    [ProducesResponseType(typeof(IReadOnlyList<CiudadDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<CiudadDto>> ObtenerCiudades()
    {
        return Ok(_catalogoCiudades.ObtenerCiudades());
    }
}
