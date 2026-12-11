using Application.Features.Explorar.Interfaces;
using Application.Features.Explorar.Services;
using CardZone.Contracts.Publicaciones;
using CardZone.Tests.Application.Publicaciones;
using FluentAssertions;
using Moq;

namespace CardZone.Tests.Application.Explorar;

public class ObtenerExplorarTests
{
    private readonly Mock<IExplorarReadRepository> _readRepoMock = new();
    private readonly List<(IReadOnlyCollection<short>? Categorias, int Maximo)> _consultas = [];
    private readonly ObtenerExplorar _useCase;

    public ObtenerExplorarTests()
    {
        _readRepoMock
            .Setup(r => r.ListarActivasRecientesAsync(
                It.IsAny<IReadOnlyCollection<short>?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyCollection<short>?, int, CancellationToken>((ids, max, _) => _consultas.Add((ids, max)))
            .ReturnsAsync((IReadOnlyCollection<short>? ids, int _, CancellationToken _) =>
                [Tarjeta(ids is null ? "reciente" : $"categorias {string.Join(",", ids)}")]);

        _useCase = new ObtenerExplorar(CatalogosDePrueba.CrearMock().Object, _readRepoMock.Object);
    }

    private static TarjetaPublicacionDto Tarjeta(string titulo) =>
        new(Guid.NewGuid(), titulo, 100m, "Venta", null, "NM", "Tegucigalpa", false);

    [Fact]
    public async Task EjecutarAsync_DevuelveCartasVideojuegosYRecientesEnOrden()
    {
        var portada = await _useCase.EjecutarAsync();

        portada.Secciones.Select(s => (s.Clave, s.Titulo)).Should().Equal(
            ("cartas", "Cartas"), ("videojuegos", "Videojuegos"), ("recientes", "Recientes"));
    }

    [Fact]
    public async Task EjecutarAsync_FiltraCadaSeccionPorLasCategoriasDeSuTipo()
    {
        var portada = await _useCase.EjecutarAsync();

        _consultas.Should().HaveCount(3);
        _consultas[0].Categorias.Should().Equal(CatalogosDePrueba.CategoriaCartas);
        _consultas[1].Categorias.Should().Equal(CatalogosDePrueba.CategoriaVideojuegos, CatalogosDePrueba.CategoriaConsolas);
        _consultas[2].Categorias.Should().BeNull();
        portada.Secciones.Select(s => s.Publicaciones.Single().Titulo)
            .Should().Equal("categorias 1", "categorias 2,3", "reciente");
    }

    [Fact]
    public async Task EjecutarAsync_PideDiezPublicacionesPorSeccion()
    {
        await _useCase.EjecutarAsync();

        _consultas.Should().OnlyContain(c => c.Maximo == 10);
    }
}
