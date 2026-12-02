using System.Reflection;
using Application.Features.Cuentas.DTOs;
using Application.Features.Usuarios.DTOs;
using Application.Features.Verificacion.DTOs;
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

    public class ActualizarPerfilRequestExample : IExamplesProvider<ActualizarPerfilRequest>
    {
        public ActualizarPerfilRequest GetExamples() => new(
            NombreUsuario: "PokeMaster99",
            Ciudad: "Tegucigalpa",
            Descripcion: "Coleccionista de Pokémon TCG y One Piece en Honduras."
        );
    }

    public class EnviarCodigoVerificacionRequestExample : IExamplesProvider<EnviarCodigoVerificacionRequest>
    {
        public EnviarCodigoVerificacionRequest GetExamples() => new(
            Telefono: "+504 9988-7766"
        );
    }

    public class ConfirmarCodigoVerificacionRequestExample : IExamplesProvider<ConfirmarCodigoVerificacionRequest>
    {
        public ConfirmarCodigoVerificacionRequest GetExamples() => new(
            Codigo: "482910"
        );
    }

    public class EstadoVerificacionResponseExample : IExamplesProvider<EstadoVerificacionResponse>
    {
    public EstadoVerificacionResponse GetExamples() => new(
        EmailEnmascarado: "us***@cardzone.test",
        CorreoVerificado: true,
        TelefonoEnmascarado: "*********0008",
        TelefonoVerificado: false,
        PuedePublicarYComprar: false
    );
}
    
    public class EnviarCodigoVerificacionResponseExample : IExamplesProvider<EnviarCodigoVerificacionResponse>
    {
        public EnviarCodigoVerificacionResponse GetExamples() => new(
            Canal: "Telefono",
            DestinoEnmascarado: "*********0008",
            ExpiraEn: DateTimeOffset.UtcNow.AddMinutes(10),
            ReintentoDisponibleEnSegundos: 60
        );
    }

    public class ConfirmarCodigoVerificacionResponseExample : IExamplesProvider<ConfirmarCodigoVerificacionResponse>
    {
        public ConfirmarCodigoVerificacionResponse GetExamples() => new(
            Canal: "Telefono",
            Verificado: true,
            CorreoVerificado: true,
            TelefonoVerificado: true,
            PuedePublicarYComprar: true
        );
    }

    public class EstadoHabilitadoResponseExample : IExamplesProvider<EstadoHabilitadoResponse>
    {
        public EstadoHabilitadoResponse GetExamples() => new(
            Habilitado: true,
            Mensaje: "Correo y teléfono verificados. Puedes publicar y comprar en CardZone."
        );
    }
}