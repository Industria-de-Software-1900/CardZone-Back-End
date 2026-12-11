using Microsoft.AspNetCore.Mvc.Filters;

namespace CardZone.API.Filters;

/// <summary>
/// Lee el formulario antes del model binding. Si no, MVC convierte el exceso de tamaño de Kestrel
/// (BadHttpRequestException 413) en un error de ModelState (400); así llega al middleware y responde 413.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class LeerFormularioAntesDelBindingAttribute : Attribute, IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        if (request.HasFormContentType)
            await request.ReadFormAsync(context.HttpContext.RequestAborted);

        await next();
    }
}
