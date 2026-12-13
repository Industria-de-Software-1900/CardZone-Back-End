using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Application.Features.Pedidos.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>
/// HU-07.2: ofertas de precio dentro del chat. Cada acción devuelve la oferta actualizada; los conflictos de estado
/// responden 409 con <c>code</c> (OfertaActivaExistente, NoEsSuTurno, OfertaResuelta, OfertaVencida, ...).
/// </summary>
[ApiController]
[Route("api/v1/ofertas")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class OfertasController : ControllerBase
{
    /// <summary>El comprador ofrece un precio (mínimo 50 % del publicado y menor que él).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(OfertaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OfertaDto>> Crear(
        [FromBody] CrearOfertaRequest request,
        [FromServices] ICrearOferta crearOferta,
        CancellationToken cancellationToken)
    {
        var oferta = await crearOferta.EjecutarAsync(request, cancellationToken);
        return Created($"/api/v1/ofertas/{oferta.Id}", oferta);
    }

    /// <summary>Una oferta con todas sus rondas (solo comprador y vendedor).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OfertaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OfertaDto>> Obtener(
        [FromRoute] Guid id,
        [FromServices] IObtenerOferta obtenerOferta,
        CancellationToken cancellationToken)
    {
        return Ok(await obtenerOferta.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>Acepta la última ronda de la otra parte (idempotente si ya está aceptada).</summary>
    [HttpPost("{id:guid}/aceptar")]
    [ProducesResponseType(typeof(OfertaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OfertaDto>> Aceptar(
        [FromRoute] Guid id,
        [FromServices] IAceptarOferta aceptarOferta,
        CancellationToken cancellationToken)
    {
        return Ok(await aceptarOferta.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>Rechaza la última ronda de la otra parte.</summary>
    [HttpPost("{id:guid}/rechazar")]
    [ProducesResponseType(typeof(OfertaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OfertaDto>> Rechazar(
        [FromRoute] Guid id,
        [FromServices] IRechazarOferta rechazarOferta,
        CancellationToken cancellationToken)
    {
        return Ok(await rechazarOferta.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>Contraoferta: un monto estrictamente entre la última oferta del comprador y la del vendedor.</summary>
    [HttpPost("{id:guid}/contraofertar")]
    [ProducesResponseType(typeof(OfertaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OfertaDto>> Contraofertar(
        [FromRoute] Guid id,
        [FromBody] ContraofertarRequest request,
        [FromServices] IContraofertarOferta contraofertarOferta,
        CancellationToken cancellationToken)
    {
        return Ok(await contraofertarOferta.EjecutarAsync(id, request, cancellationToken));
    }

    /// <summary>Checkout de una oferta aceptada: crea el pedido al monto acordado (solo el comprador).</summary>
    [HttpPost("{id:guid}/pedido")]
    [ProducesResponseType(typeof(PedidoCreadoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PedidoCreadoResponse>> Pagar(
        [FromRoute] Guid id,
        [FromBody] PagarOfertaRequest request,
        [FromServices] IPagarOferta pagarOferta,
        CancellationToken cancellationToken)
    {
        var pedido = await pagarOferta.EjecutarAsync(id, request, cancellationToken);
        return Created($"/api/v1/pedidos/{pedido.Id}/pago", pedido);
    }
}
