using CardZone.API.Extensions;
using CardZone.API.Middleware;
using CardZone.Application;
using CardZone.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddJwtAuthentication(builder.Configuration, builder.Environment)
    .AddSwaggerDocumentation();

builder.Services.AddControllers();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Politica de Front", policy =>
    {
        policy.WithOrigins("http://localhost:8081") //CAMBIAR A PUERTO LOCAL
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

//impplementamos politicas de CORS
app.UseCors("Politica de Front");