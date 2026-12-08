using Application.Features.Catalogos.DTOs;
using Application.Features.Catalogos.Interfaces;
using Application.Features.Catalogos.Services;
using Core.Constants;
using Core.Enums;
using FluentAssertions;
using Moq;

namespace CardZone.Tests.Application.Catalogos;

public class ObtenerCatalogosPublicacionTests
{
    private readonly Mock<ICatalogosPublicacionReadRepository> _repoMock = new();

    [Fact]
    public async Task EjecutarAsync_ConDatosDelRepositorio_DevuelveListasConstantesYGuiaAgrupadaPorTipo()
    {
        IReadOnlyList<CategoriaDto> categorias = [new(1, "cartas-tcg", "Cartas TCG", nameof(TipoCategoria.Carta), 1)];
        IReadOnlyList<ItemCatalogoDto> juegos = [new(2, "Magic: The Gathering"), new(1, "Pokémon")];
        IReadOnlyList<ItemCatalogoDto> plataformas = [new(1, "NES")];
        IReadOnlyList<CondicionDto> condiciones =
        [
            new(nameof(TipoCategoria.Carta), "LP", "Lightly Played", "Desgaste leve.", null, 2),
            new(nameof(TipoCategoria.Videojuego), "CIB", "Completo en caja (CIB)", "Juego, caja y manual.", null, 2),
            new(nameof(TipoCategoria.Carta), "NM", "Near Mint", "Como nueva.", null, 1),
            new(nameof(TipoCategoria.Videojuego), "SELLADO", "Nuevo sellado", "Sellado de fábrica.", null, 1)
        ];

        _repoMock.Setup(r => r.ObtenerCategoriasAsync(It.IsAny<CancellationToken>())).ReturnsAsync(categorias);
        _repoMock.Setup(r => r.ObtenerJuegosActivosAsync(It.IsAny<CancellationToken>())).ReturnsAsync(juegos);
        _repoMock.Setup(r => r.ObtenerPlataformasActivasAsync(It.IsAny<CancellationToken>())).ReturnsAsync(plataformas);
        _repoMock.Setup(r => r.ObtenerGuiaCondicionesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(condiciones);

        var resultado = await new ObtenerCatalogosPublicacion(_repoMock.Object).EjecutarAsync();

        resultado.Categorias.Should().BeEquivalentTo(categorias);
        resultado.Juegos.Should().Equal(juegos);
        resultado.Plataformas.Should().Equal(plataformas);
        resultado.Idiomas.Should().Equal("Español", "Inglés", "Japonés");
        resultado.Regiones.Should().Equal("NTSC-U", "NTSC-J", "PAL", "Libre");
        resultado.GuiaCondiciones.Keys.Should().BeEquivalentTo(nameof(TipoCategoria.Carta), nameof(TipoCategoria.Videojuego));
        resultado.GuiaCondiciones[nameof(TipoCategoria.Carta)].Select(c => c.Codigo).Should().Equal("NM", "LP");
        resultado.GuiaCondiciones[nameof(TipoCategoria.Videojuego)].Select(c => c.Codigo).Should().Equal("SELLADO", "CIB");
    }
}
