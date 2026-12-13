using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using CardZone.API.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers;

/// <summary>
/// HU-07.1: chat comprador–vendedor. Los mensajes de texto se envían por el hub /hubs/chat (EnviarMensaje);
/// aquí van la bandeja, el historial, la foto y la marca de leído. Solo los participantes ven la conversación (404).
/// </summary>
[ApiController]
[Route("api/v1/conversaciones")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class ConversacionesController : ControllerBase
{
    private const long LimiteSolicitudFotoBytes = 6 * 1024 * 1024;

    /// <summary>Conversaciones del usuario con su último mensaje y los no leídos; la más reciente primero.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ConversacionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ConversacionDto>>> Listar(
        [FromServices] IListarConversaciones listarConversaciones,
        CancellationToken cancellationToken)
    {
        return Ok(await listarConversaciones.EjecutarAsync(cancellationToken));
    }

    /// <summary>Abre el chat sobre una publicación activa (201) o devuelve el que ya existía (200).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(AbrirConversacionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(AbrirConversacionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AbrirConversacionResponse>> Abrir(
        [FromBody] AbrirConversacionRequest request,
        [FromServices] IAbrirConversacion abrirConversacion,
        CancellationToken cancellationToken)
    {
        var resultado = await abrirConversacion.EjecutarAsync(request, cancellationToken);
        var respuesta = new AbrirConversacionResponse(resultado.Id);
        return resultado.Creada
            ? Created($"/api/v1/conversaciones/{resultado.Id}", respuesta)
            : Ok(respuesta);
    }

    /// <summary>Encabezado del chat: anuncio e interlocutor.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ConversacionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConversacionDto>> Obtener(
        [FromRoute] Guid id,
        [FromServices] IObtenerConversacion obtenerConversacion,
        CancellationToken cancellationToken)
    {
        return Ok(await obtenerConversacion.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>Últimos mensajes (por defecto 100, máximo 200), del más antiguo al más nuevo.</summary>
    [HttpGet("{id:guid}/mensajes")]
    [ProducesResponseType(typeof(IReadOnlyList<MensajeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MensajeDto>>> ListarMensajes(
        [FromRoute] Guid id,
        [FromQuery] ListarMensajesQuery query,
        [FromServices] IListarMensajes listarMensajes,
        CancellationToken cancellationToken)
    {
        return Ok(await listarMensajes.EjecutarAsync(id, query, cancellationToken));
    }

    /// <summary>HU-07.2: ofertas de la conversación con sus rondas, la más antigua primero (403 si no participa).</summary>
    [HttpGet("{id:guid}/ofertas")]
    [ProducesResponseType(typeof(IReadOnlyList<OfertaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<OfertaDto>>> ListarOfertas(
        [FromRoute] Guid id,
        [FromServices] IListarOfertasConversacion listarOfertas,
        CancellationToken cancellationToken)
    {
        return Ok(await listarOfertas.EjecutarAsync(id, cancellationToken));
    }

    /// <summary>Marca como leídos los mensajes del otro participante.</summary>
    [HttpPost("{id:guid}/leer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarcarLeida(
        [FromRoute] Guid id,
        [FromServices] IMarcarConversacionLeida marcarLeida,
        CancellationToken cancellationToken)
    {
        await marcarLeida.EjecutarAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Envía una foto (campo 'archivo': JPG, PNG o WebP hasta 5 MB); llega en vivo como MensajeRecibido.</summary>
    [HttpPost("{id:guid}/mensajes/foto")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(LimiteSolicitudFotoBytes)]
    [LeerFormularioAntesDelBinding] // Sin esto Kestrel devuelve 400 genérico en vez de 413 al pasar el límite.
    [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<MensajeDto>> EnviarFoto(
        [FromRoute] Guid id,
        IFormFile? archivo,
        [FromServices] IEnviarMensajeFoto enviarFoto,
        CancellationToken cancellationToken)
    {
        if (archivo is null)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Archivo requerido",
                Detail = "Debes adjuntar un archivo de imagen en el campo 'archivo'.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        await using var stream = archivo.OpenReadStream();
        var mensaje = await enviarFoto.EjecutarAsync(
            id, stream, archivo.FileName, archivo.ContentType, archivo.Length, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, mensaje);
    }
}
