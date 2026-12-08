using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Validators;
using FluentAssertions;

namespace CardZone.Tests.Application.Publicaciones;

public class DetalleTcgValidatorTests
{
    private readonly DetalleTcgValidator _validator = new(CatalogosDePrueba.CrearMock().Object);

    private static DetalleTcgRequest Valido() =>
        new(CatalogosDePrueba.JuegoPokemon, "Base Set", "Español", "4/102");

    [Fact]
    public async Task ValidateAsync_ConDatosValidos_EsValido()
    {
        var resultado = await _validator.ValidateAsync(Valido());

        resultado.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_SinNumeroCarta_EsValido()
    {
        var resultado = await _validator.ValidateAsync(Valido() with { NumeroCarta = null });

        resultado.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_SinJuego_FallaEnJuegoId()
    {
        var resultado = await _validator.ValidateAsync(Valido() with { JuegoId = 0 });

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DetalleTcgRequest.JuegoId));
    }

    [Fact]
    public async Task ValidateAsync_ConJuegoInactivoOInexistente_FallaEnJuegoId()
    {
        var resultado = await _validator.ValidateAsync(
            Valido() with { JuegoId = CatalogosDePrueba.JuegoInactivoOInexistente });

        resultado.Errors.Should().ContainSingle(e =>
            e.PropertyName == nameof(DetalleTcgRequest.JuegoId) && e.ErrorMessage.Contains("no está activo"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ValidateAsync_SinSetEdicion_FallaEnSetEdicion(string setEdicion)
    {
        var resultado = await _validator.ValidateAsync(Valido() with { SetEdicion = setEdicion });

        resultado.Errors.Should().Contain(e => e.PropertyName == nameof(DetalleTcgRequest.SetEdicion));
    }

    [Fact]
    public async Task ValidateAsync_ConSetEdicionDe80Caracteres_EsValido()
    {
        var resultado = await _validator.ValidateAsync(Valido() with { SetEdicion = new string('a', 80) });

        resultado.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_ConSetEdicionDe81Caracteres_FallaEnSetEdicion()
    {
        var resultado = await _validator.ValidateAsync(Valido() with { SetEdicion = new string('a', 81) });

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DetalleTcgRequest.SetEdicion));
    }

    [Theory]
    [InlineData("Español")]
    [InlineData("Inglés")]
    [InlineData("Japonés")]
    public async Task ValidateAsync_ConIdiomaDeLaLista_EsValido(string idioma)
    {
        var resultado = await _validator.ValidateAsync(Valido() with { Idioma = idioma });

        resultado.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("Francés")]
    [InlineData("español")]
    public async Task ValidateAsync_ConIdiomaVacioOFueraDeLaLista_FallaEnIdioma(string idioma)
    {
        var resultado = await _validator.ValidateAsync(Valido() with { Idioma = idioma });

        resultado.Errors.Should().Contain(e => e.PropertyName == nameof(DetalleTcgRequest.Idioma));
    }

    [Fact]
    public async Task ValidateAsync_ConNumeroCartaDe21Caracteres_FallaEnNumeroCarta()
    {
        var resultado = await _validator.ValidateAsync(Valido() with { NumeroCarta = new string('1', 21) });

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DetalleTcgRequest.NumeroCarta));
    }
}
