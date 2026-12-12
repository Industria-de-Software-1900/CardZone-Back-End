using Application.Common.DTOs;
using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CardZone.API.Controllers;

/// <summary>
/// HU-10.1: pago por transferencia. El comprador sube el comprobante y el vendedor lo confirma o rechaza.
/// Todas las rutas devuelven el estado del pago actualizado.
/// </summary>
[ApiController]
[Route("api/v1/pedidos/{id:guid}")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
public class PagosController : ControllerBase
{
    // Holgura para los encabezados multipart sobre el máximo de 5 MB del archivo (lo valida el caso de uso).
    private const long LimiteSolicitudComprobanteBytes = 6 * 1024 * 1024;

    /// <summary>Estado del pago del pedido, para el comprador o el vendedor.</summary>
    [HttpGet("pago")]
    [ProducesResponseType(typeof(PagoPedidoResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagoPedidoResponse>> ObtenerPago(
        [FromRoute] Guid id,
        [FromServices] IObtenerPago obtenerPago,
        CancellationToken cancellationToken)
    {
        return Ok(await obtenerPago.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>
    /// Solo el comprador: sube el comprobante (JPG, PNG, WebP o PDF de hasta 5 MB) en el campo 'archivo'.
    /// Tras un rechazo puede subir otro. El vendedor tiene 48 horas para responder.
    /// </summary>
    [HttpPost("comprobante")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(LimiteSolicitudComprobanteBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimiteSolicitudComprobanteBytes)]
    [ProducesResponseType(typeof(PagoPedidoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PagoPedidoResponse>> SubirComprobante(
        [FromRoute] Guid id,
        IFormFile? archivo,
        [FromServices] ISubirComprobante subirComprobante,
        CancellationToken cancellationToken)
    {
        await using var stream = archivo?.OpenReadStream();
        var archivoSubido = archivo is null
            ? null
            : new ArchivoSubido(stream!, archivo.FileName, archivo.ContentType, archivo.Length);

        var pago = await subirComprobante.EjecutarAsync(
            new SubirComprobanteRequest(id, archivoSubido), cancellationToken);
        return Ok(pago);
    }

    /// <summary>Solo el vendedor: confirma el comprobante en revisión y el pedido pasa a Pagado.</summary>
    [HttpPost("pago/confirmar")]
    [ProducesResponseType(typeof(PagoPedidoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PagoPedidoResponse>> ConfirmarPago(
        [FromRoute] Guid id,
        [FromServices] IConfirmarPago confirmarPago,
        CancellationToken cancellationToken)
    {
        return Ok(await confirmarPago.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>
    /// Solo el vendedor: rechaza el comprobante en revisión con un motivo opcional.
    /// El pedido no avanza y el comprador puede subir otro comprobante.
    /// </summary>
    [HttpPost("pago/rechazar")]
    [ProducesResponseType(typeof(PagoPedidoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PagoPedidoResponse>> RechazarPago(
        [FromRoute] Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RechazarPagoRequest? request,
        [FromServices] IRechazarPago rechazarPago,
        CancellationToken cancellationToken)
    {
        return Ok(await rechazarPago.EjecutarAsync(id, request ?? new RechazarPagoRequest(null), cancellationToken));
    }
}
