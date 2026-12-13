using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using CardZone.API.Filters;
using Microsoft.AspNetCore.Mvc;

namespace CardZone.API.Controllers.Admin;

/// <summary>HU-15.1: transacciones (pagos de pedidos y cobros de CARDZONE) y confirmación de destacados.</summary>
[Route("api/v1/admin/transacciones")]
public class AdminTransaccionesController : ControladorAdminBase
{
    public const string EntidadAuditoria = "transaccion";

    [HttpGet]
    [ProducesResponseType(typeof(PaginadoResponse<TransaccionAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginadoResponse<TransaccionAdminDto>>> Listar(
        [FromQuery] FiltroTransaccionesAdmin filtro,
        [FromServices] IListarTransaccionesAdmin listar,
        CancellationToken cancellationToken)
    {
        return Ok(await listar.EjecutarAsync(filtro, cancellationToken));
    }

    /// <summary>Confirma el pago de un destacado: la transacción queda Confirmada y el destacado Activo desde ahora.</summary>
    [HttpPost("{id:guid}/confirmar")]
    [Auditar(EntidadAuditoria, "ConfirmarDestacado")]
    [ProducesResponseType(typeof(DestacadoConfirmadoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DestacadoConfirmadoResponse>> ConfirmarDestacado(
        [FromRoute] Guid id,
        [FromServices] IConfirmarTransaccionDestacado confirmar,
        CancellationToken cancellationToken)
    {
        return Ok(await confirmar.EjecutarAsync(id, cancellationToken));
    }
}
