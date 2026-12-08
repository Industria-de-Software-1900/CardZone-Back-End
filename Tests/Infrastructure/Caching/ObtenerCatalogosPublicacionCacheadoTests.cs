using Application.Features.Catalogos.Interfaces;
using CardZone.Tests.Application.Publicaciones;
using FluentAssertions;
using Infrastructure.Caching;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace CardZone.Tests.Infrastructure.Caching;

public class ObtenerCatalogosPublicacionCacheadoTests
{
    [Fact]
    public async Task EjecutarAsync_LlamadoDosVeces_ConsultaElServicioUnaSolaVez()
    {
        var innerMock = CatalogosDePrueba.CrearMock();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var decorator = new ObtenerCatalogosPublicacionCacheado(innerMock.Object, cache);

        var primera = await decorator.EjecutarAsync();
        var segunda = await decorator.EjecutarAsync();

        segunda.Should().BeSameAs(primera);
        innerMock.Verify(s => s.EjecutarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void Duracion_EsDeUnaHora()
    {
        ObtenerCatalogosPublicacionCacheado.Duracion.Should().Be(TimeSpan.FromHours(1));
    }

    [Fact]
    public void Decorar_ConServicioRegistrado_ResuelveElDecoratorEnvolviendoAlOriginal()
    {
        var innerMock = CatalogosDePrueba.CrearMock();
        var services = new ServiceCollection();
        services.AddMemoryCache();
        services.AddScoped(_ => innerMock.Object);

        services.Decorar<IObtenerCatalogosPublicacion, ObtenerCatalogosPublicacionCacheado>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IObtenerCatalogosPublicacion>()
            .Should().BeOfType<ObtenerCatalogosPublicacionCacheado>();
    }

    [Fact]
    public void Decorar_SinServicioRegistrado_LanzaInvalidOperationException()
    {
        var services = new ServiceCollection();

        var accion = () => services.Decorar<IObtenerCatalogosPublicacion, ObtenerCatalogosPublicacionCacheado>();

        accion.Should().Throw<InvalidOperationException>();
    }
}
