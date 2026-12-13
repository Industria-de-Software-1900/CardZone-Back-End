using System.Runtime.ExceptionServices;
using Application.Common.Interfaces;
using Application.Features.Administracion.Interfaces;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CardZone.API.Filters;

/// <summary>
/// HU-15.1: filtro global que audita las acciones marcadas con [Auditar]. Ejecuta la acción y la fila de
/// accion_admin en una misma transacción: si la acción falla no hay auditoría, y si la auditoría falla
/// el cambio se revierte. El caso de uso puede detallar antes/después con IContextoAuditoriaAdmin; si no,
/// se guarda el cuerpo del request como "después".
/// </summary>
public class FiltroAccionesAuditadas : IAsyncActionFilter
{
    public const int LongitudMaximaEntidadId = 60;
    private static readonly string[] ClavesRutaEntidad = ["id", "clave"];

    private readonly IUnitOfWork _unitOfWork;
    private readonly IRegistroAuditoriaAdmin _registro;
    private readonly IContextoAuditoriaAdmin _contexto;

    public FiltroAccionesAuditadas(IUnitOfWork unitOfWork, IRegistroAuditoriaAdmin registro, IContextoAuditoriaAdmin contexto)
    {
        _unitOfWork = unitOfWork;
        _registro = registro;
        _contexto = contexto;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var auditar = context.ActionDescriptor.EndpointMetadata.OfType<AuditarAttribute>().LastOrDefault();
        if (auditar is null || !EsCambio(context.HttpContext.Request.Method))
        {
            await next();
            return;
        }

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var ejecutado = await next();

            if (ejecutado.Exception is not null && !ejecutado.ExceptionHandled)
            {
                // Se relanza para que la transacción se revierta; el middleware la traduce a HTTP.
                ejecutado.ExceptionHandled = true;
                ExceptionDispatchInfo.Capture(ejecutado.Exception).Throw();
            }

            if (!EsExitoso(ejecutado))
                return;

            var detalle = _contexto.Detalle;
            _registro.Registrar(
                auditar.Accion,
                auditar.Entidad,
                Recortar(detalle?.EntidadId ?? EntidadIdDeRuta(context)),
                detalle?.Antes,
                detalle is null ? CuerpoDe(context) : detalle.Despues);

            await _unitOfWork.SaveChangesAsync(ct);
        }, context.HttpContext.RequestAborted);
    }

    public static bool EsCambio(string metodo) =>
        HttpMethods.IsPost(metodo) || HttpMethods.IsPut(metodo) || HttpMethods.IsPatch(metodo) || HttpMethods.IsDelete(metodo);

    private static bool EsExitoso(ActionExecutedContext ejecutado)
    {
        var codigo = ejecutado.Result is IStatusCodeActionResult { StatusCode: { } c } ? c : StatusCodes.Status200OK;
        return codigo is >= 200 and < 300;
    }

    private static string EntidadIdDeRuta(ActionExecutingContext context)
    {
        foreach (var clave in ClavesRutaEntidad)
        {
            if (context.RouteData.Values.TryGetValue(clave, out var valor) && valor is not null)
                return valor.ToString()!;
        }
        return "-";
    }

    private static object? CuerpoDe(ActionExecutingContext context)
    {
        var parametro = context.ActionDescriptor.Parameters
            .FirstOrDefault(p => p.BindingInfo?.BindingSource == BindingSource.Body);
        return parametro is not null && context.ActionArguments.TryGetValue(parametro.Name, out var cuerpo) ? cuerpo : null;
    }

    private static string Recortar(string valor) =>
        valor.Length <= LongitudMaximaEntidadId ? valor : valor[..LongitudMaximaEntidadId];
}
