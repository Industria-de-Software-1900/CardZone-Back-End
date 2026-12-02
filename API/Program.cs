using API.Services;
using Application.Common.Interfaces;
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

builder.Services.AddCors(options =>
{
    options.AddPolicy("Politica de Front", policy =>
    {
        policy.WithOrigins("http://localhost:8081")
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors("Politica de Front");
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}



app.MapControllers();
app.Run();
