using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>
/// HU-07.2: negociación de precio con ofertas formales (contrato docs/api/contrato-ofertas.md del front).
/// Solo comprador y vendedor ven y responden; responde quien no hizo la última oferta. Una oferta respondida
/// o vencida (48 h) responde 409 con code OfertaResuelta u OfertaVencida. Aceptar crea el pedido al precio acordado.
/// </summary>
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
[Authorize]
public class OfertasController : ControllerBase
{
    /// <summary>
    /// El comprador ofrece un precio menor al publicado (mínimo 50 %). Abre la conversación si no existe.
    /// Si ya tiene una oferta abierta en esa publicación, 409 OfertaActivaExistente con su conversacionId.
    /// </summary>
    [HttpPost("ofertas")]
    [Authorize(Policy = "ContactoVerificado")]
    [ProducesResponseType(typeof(OfertaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OfertaDto>> Crear(
        [FromBody] CrearOfertaRequest request,
        [FromServices] ICrearOferta crearOferta,
        CancellationToken cancellationToken)
    {
        var oferta = await crearOferta.EjecutarAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = oferta.Id }, oferta);
    }

    /// <summary>Igual que POST /ofertas, dentro de una conversación existente.</summary>
    [HttpPost("conversaciones/{id:guid}/ofertas")]
    [Authorize(Policy = "ContactoVerificado")]
    [ProducesResponseType(typeof(OfertaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OfertaDto>> CrearEnConversacion(
        Guid id,
        [FromBody] MontoOfertaRequest request,
        [FromServices] ICrearOferta crearOferta,
        CancellationToken cancellationToken)
    {
        var oferta = await crearOferta.EjecutarEnConversacionAsync(id, request, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = oferta.Id }, oferta);
    }

    /// <summary>Negociaciones de la conversación, de la más antigua a la más reciente.</summary>
    [HttpGet("conversaciones/{id:guid}/ofertas")]
    [ProducesResponseType(typeof(IReadOnlyList<OfertaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<OfertaDto>>> ListarDeConversacion(
        Guid id,
        [FromServices] IListarOfertasConversacion listar,
        CancellationToken cancellationToken)
    {
        return Ok(await listar.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>La negociación a la que pertenece la oferta.</summary>
    [HttpGet("ofertas/{id:guid}")]
    [ProducesResponseType(typeof(OfertaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OfertaDto>> Obtener(
        Guid id,
        [FromServices] IObtenerOferta obtener,
        CancellationToken cancellationToken)
    {
        return Ok(await obtener.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>Acepta el último monto y crea el pedido (pedidoId en la respuesta). Repetirlo devuelve lo mismo.</summary>
    [HttpPost("ofertas/{id:guid}/aceptar")]
    [ProducesResponseType(typeof(OfertaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OfertaDto>> Aceptar(
        Guid id,
        [FromServices] IAceptarOferta aceptar,
        CancellationToken cancellationToken)
    {
        return Ok(await aceptar.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>Rechaza la oferta vigente.</summary>
    [HttpPost("ofertas/{id:guid}/rechazar")]
    [ProducesResponseType(typeof(OfertaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OfertaDto>> Rechazar(
        Guid id,
        [FromServices] IRechazarOferta rechazar,
        CancellationToken cancellationToken)
    {
        return Ok(await rechazar.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>
    /// Propone otro monto: crea una oferta hija y cierra la anterior. Debe quedar entre la última oferta del
    /// comprador y la última del vendedor (o el precio publicado).
    /// </summary>
    [HttpPost("ofertas/{id:guid}/contraofertar")]
    [ProducesResponseType(typeof(OfertaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OfertaDto>> Contraofertar(
        Guid id,
        [FromBody] MontoOfertaRequest request,
        [FromServices] IContraofertar contraofertar,
        CancellationToken cancellationToken)
    {
        return Ok(await contraofertar.EjecutarAsync(id, request, cancellationToken));
    }
}
