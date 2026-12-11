using Application.Common.Interfaces;
using FluentAssertions;
using Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Moq;

namespace CardZone.Tests.Infrastructure.Storage;

/// <summary>Almacenamiento:Proveedor elige R2 (por defecto) o Local; R2 valida sus credenciales.</summary>
public class AlmacenamientoServiceCollectionExtensionsTests
{
    private static readonly Dictionary<string, string?> R2Valido = new()
    {
        ["R2:AccountId"] = "057c15bcc311f6d8279355b584b09c91",
        ["R2:AccessKeyId"] = "id",
        ["R2:SecretAccessKey"] = "secreto",
        ["R2:Bucket"] = "cardzone-media",
        ["R2:PublicBaseUrl"] = "https://media.cardzone.hn"
    };

    private static ServiceProvider Construir(Dictionary<string, string?> valores)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(valores).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Mock.Of<IHostEnvironment>());
        services.AddAlmacenamientoArchivos(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void AddAlmacenamientoArchivos_SinProveedor_UsaR2()
    {
        using var provider = Construir(R2Valido);

        provider.GetRequiredService<IAlmacenamientoArchivos>().Should().BeOfType<R2AlmacenamientoArchivos>();
    }

    [Fact]
    public void AddAlmacenamientoArchivos_ProveedorLocal_UsaDiscoSinPedirCredencialesR2()
    {
        using var provider = Construir(new() { ["Almacenamiento:Proveedor"] = "local" });

        provider.GetRequiredService<IAlmacenamientoArchivos>().Should().BeOfType<AlmacenamientoArchivosLocal>();
    }

    [Fact]
    public void AddAlmacenamientoArchivos_ProveedorDesconocido_FallaAlRegistrar()
    {
        var accion = () => Construir(new() { ["Almacenamiento:Proveedor"] = "S3" });

        accion.Should().Throw<InvalidOperationException>().WithMessage("*Proveedor*");
    }

    [Theory]
    [InlineData("R2:AccountId", "https://057c15bcc311f6d8279355b584b09c91.r2.cloudflarestorage.com", "*AccountId*")]
    [InlineData("R2:PublicBaseUrl", null, "*PublicBaseUrl*")]
    [InlineData("R2:SecretAccessKey", null, "*SecretAccessKey*")]
    [InlineData("R2:Bucket", "", "*Bucket*")]
    public void AddAlmacenamientoArchivos_R2ConConfiguracionInvalida_FallaLaValidacion(string clave, string? valor, string mensaje)
    {
        var valores = new Dictionary<string, string?>(R2Valido) { [clave] = valor };
        using var provider = Construir(valores);

        var accion = () => provider.GetRequiredService<IOptions<R2Options>>().Value;

        accion.Should().Throw<OptionsValidationException>().WithMessage(mensaje);
    }
}
