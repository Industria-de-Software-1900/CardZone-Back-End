using CardZone.API.Filters;
using API.Authorization;
using API.Services;
using Application.Common.Interfaces;
using CardZone.API.Extensions;
using CardZone.API.Middleware;
using CardZone.Application;
using CardZone.Infrastructure;
using Core.Constants;
using Infrastructure.Notifications.TiempoReal;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddJwtAuthentication(builder.Configuration, builder.Environment)
    .AddSwaggerDocumentation();

// HU-15.1: audita las acciones de administrador marcadas con [Auditar].
builder.Services.AddControllers(options => options.Filters.Add<FiltroAccionesAuditadas>());

builder.Services.AddCors(options =>
{
    options.AddPolicy("Politica de Front", policy =>
    {
        policy.WithOrigins("http://localhost:8081")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials(); // SignalR (negotiate) desde el navegador
    });
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IAuthorizationHandler, ContactoVerificadoHandler>();
// Exigir correo y teléfono verificados (HU-01.3). Apagado temporalmente para pruebas:
// con Autorizacion:ExigirContactoVerificado=false la política solo pide sesión iniciada.
var exigirContactoVerificado = builder.Configuration.GetValue("Autorizacion:ExigirContactoVerificado", true);
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ContactoVerificado", policy =>
    {
        policy.RequireAuthenticatedUser();
        if (exigirContactoVerificado)
            policy.AddRequirements(new ContactoVerificadoRequirement());
    });
    options.AddPolicy(PoliticasAutorizacion.SoloAdmin, policy =>
        policy.RequireRole(RolesUsuario.Administrador, RolesUsuario.SuperAdministrador));
    options.AddPolicy(PoliticasAutorizacion.Verificador, policy =>
        policy.RequireRole(RolesUsuario.Verificador));
});
var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

// Con almacenamiento Local las fotos viven en wwwroot/uploads y la API las sirve; con R2 las sirve Cloudflare.
if (string.Equals(app.Configuration["Almacenamiento:Proveedor"], "Local", StringComparison.OrdinalIgnoreCase))
{
    app.UseStaticFiles();
}

app.UseCors("Politica de Front");
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}



app.MapControllers();
app.MapHub<NotificacionesHub>(NotificacionesHub.Ruta);
app.MapHub<ChatHub>(ChatHub.Ruta);
app.Run();
