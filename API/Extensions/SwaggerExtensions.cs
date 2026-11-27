using System.Reflection;
using Application.Features.Cuentas.DTOs;
using Swashbuckle.AspNetCore.Filters;

namespace CardZone.API.Extensions;

public class RegistroRequestExample : IExamplesProvider<RegistroRequest>
{
    public RegistroRequest GetExamples() => new(
        Usuario: "duelista_hn",
        Correo: "duelista@cardzone.hn",
        Contrasena: "Password123",
        Ciudad: "Tegucigalpa",
        Telefono: "+50499887766"
    );
}

public class LoginRequestExample : IExamplesProvider<LoginRequest>
{
    public LoginRequest GetExamples() => new("PokeMaster99", "Password123");
}

public static class SwaggerExtensions
{
    public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.ExampleFilters();

            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }
        });

        services.AddSwaggerExamplesFromAssemblyOf<RegistroRequestExample>();

        return services;
    }

    public class RecuperarContrasenaRequestExample : IExamplesProvider<RecuperarContrasenaRequest>
    {
        public RecuperarContrasenaRequest GetExamples() => new("pokemaster@cardzone.test");
    }

    public class RestablecerContrasenaRequestExample : IExamplesProvider<RestablecerContrasenaRequest>
    {
        public RestablecerContrasenaRequest GetExamples() => new(
            Correo: "pokemaster@cardzone.test",
            Token: "CfDJ8N...token_recibido_en_el_enlace",
            NuevaContrasena: "NuevaPassword123"
        );
    }
}