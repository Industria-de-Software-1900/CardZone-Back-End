using System;
using Application.Features.Catalogos.DTOs;
using Application.Features.Catalogos.Interfaces;
using CardZone.Application.Features.Catalogos.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

[ApiController]
[Route("api/v1/catalogos")]
[Produces("application/json")]
public class CatalogosController : ControllerBase
{
    private readonly ICatalogoCiudadesService _catalogoCiudades;
    private readonly IObtenerCatalogosPublicacion _obtenerCatalogosPublicacion;

    public CatalogosController(
        ICatalogoCiudadesService catalogoCiudades,
        IObtenerCatalogosPublicacion obtenerCatalogosPublicacion)
    {
        _catalogoCiudades = catalogoCiudades;
        _obtenerCatalogosPublicacion = obtenerCatalogosPublicacion;
    }

    /// <summary>
    /// Obtiene las listas del formulario de publicar: categorías, juegos, plataformas,
    /// idiomas, regiones y la guía de condiciones agrupada por tipo.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(CatalogosPublicacionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CatalogosPublicacionResponse>> ObtenerCatalogos(CancellationToken cancellationToken)
    {
        return Ok(await _obtenerCatalogosPublicacion.EjecutarAsync(cancellationToken));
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
