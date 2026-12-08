using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Validators;
using FluentAssertions;

namespace CardZone.Tests.Application.Publicaciones;

public class DatosCategoriaRequestValidatorTests
{
    private readonly DatosCategoriaRequestValidator _validator;

    private static readonly DetalleTcgRequest DetalleTcgValido =
        new(CatalogosDePrueba.JuegoPokemon, "Base Set", "Inglés", null);

    private static readonly DetalleVideojuegoRequest DetalleVideojuegoValido =
        new(CatalogosDePrueba.PlataformaSnes, "PAL", null);

    public DatosCategoriaRequestValidatorTests()
    {
        var catalogos = CatalogosDePrueba.CrearMock().Object;
        _validator = new DatosCategoriaRequestValidator(
            catalogos,
            new DetalleTcgValidator(catalogos),
            new DetalleVideojuegoValidator(catalogos));
    }

    private static DatosCategoriaRequest Carta(string condicion = "NM") =>
        new(CatalogosDePrueba.CategoriaCartas, condicion, DetalleTcgValido, null);

    private static DatosCategoriaRequest Videojuego(short categoriaId, string condicion = "CIB") =>
        new(categoriaId, condicion, null, DetalleVideojuegoValido);

    [Fact]
    public async Task ValidateAsync_CartaConCondicionDeLaGuia_EsValido()
    {
        var resultado = await _validator.ValidateAsync(Carta());

        resultado.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(CatalogosDePrueba.CategoriaVideojuegos)]
    [InlineData(CatalogosDePrueba.CategoriaConsolas)]
    public async Task ValidateAsync_CategoriaTipoVideojuegoConCondicionDeLaGuia_EsValido(short categoriaId)
    {
        var resultado = await _validator.ValidateAsync(Videojuego(categoriaId));

        resultado.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("Buen estado")]
    [InlineData("nm")]
    public async Task ValidateAsync_CondicionEnTextoLibre_FallaEnCondicionDeclarada(string condicion)
    {
        var resultado = await _validator.ValidateAsync(Carta(condicion));

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DatosCategoriaRequest.CondicionDeclarada));
    }

    [Fact]
    public async Task ValidateAsync_CartaConCondicionDeVideojuego_FallaEnCondicionDeclarada()
    {
        var resultado = await _validator.ValidateAsync(Carta("CIB"));

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DatosCategoriaRequest.CondicionDeclarada));
    }

    [Fact]
    public async Task ValidateAsync_VideojuegoConCondicionDeCarta_FallaEnCondicionDeclarada()
    {
        var resultado = await _validator.ValidateAsync(Videojuego(CatalogosDePrueba.CategoriaVideojuegos, "NM"));

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DatosCategoriaRequest.CondicionDeclarada));
    }

    [Fact]
    public async Task ValidateAsync_SinCondicion_FallaEnCondicionDeclarada()
    {
        var resultado = await _validator.ValidateAsync(Carta(""));

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DatosCategoriaRequest.CondicionDeclarada));
    }

    [Fact]
    public async Task ValidateAsync_CategoriaTipoOtro_FallaEnCategoriaId()
    {
        var request = new DatosCategoriaRequest(CatalogosDePrueba.CategoriaOtros, "NM", null, null);

        var resultado = await _validator.ValidateAsync(request);

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DatosCategoriaRequest.CategoriaId));
    }

    [Fact]
    public async Task ValidateAsync_CategoriaInexistente_FallaEnCategoriaId()
    {
        var resultado = await _validator.ValidateAsync(Carta() with { CategoriaId = 99 });

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DatosCategoriaRequest.CategoriaId));
    }

    [Fact]
    public async Task ValidateAsync_CartaSinDetalleTcg_FallaEnDetalleTcg()
    {
        var resultado = await _validator.ValidateAsync(Carta() with { DetalleTcg = null });

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DatosCategoriaRequest.DetalleTcg));
    }

    [Fact]
    public async Task ValidateAsync_CartaConDetalleVideojuego_FallaEnDetalleVideojuego()
    {
        var resultado = await _validator.ValidateAsync(Carta() with { DetalleVideojuego = DetalleVideojuegoValido });

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DatosCategoriaRequest.DetalleVideojuego));
    }

    [Fact]
    public async Task ValidateAsync_VideojuegoSinDetalleVideojuego_FallaEnDetalleVideojuego()
    {
        var resultado = await _validator.ValidateAsync(
            Videojuego(CatalogosDePrueba.CategoriaVideojuegos) with { DetalleVideojuego = null });

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DatosCategoriaRequest.DetalleVideojuego));
    }

    [Fact]
    public async Task ValidateAsync_CartaConDetalleTcgInvalido_PropagaErrorDelDetalle()
    {
        var resultado = await _validator.ValidateAsync(
            Carta() with { DetalleTcg = DetalleTcgValido with { Idioma = "Francés" } });

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == "DetalleTcg.Idioma");
    }
}
