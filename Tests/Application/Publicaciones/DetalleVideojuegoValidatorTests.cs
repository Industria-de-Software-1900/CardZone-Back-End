using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Validators;
using FluentAssertions;

namespace CardZone.Tests.Application.Publicaciones;

public class DetalleVideojuegoValidatorTests
{
    private readonly DetalleVideojuegoValidator _validator = new(CatalogosDePrueba.CrearMock().Object);

    private static DetalleVideojuegoRequest Valido() =>
        new(CatalogosDePrueba.PlataformaSnes, "NTSC-U", "Caja y manual originales");

    [Fact]
    public async Task ValidateAsync_ConDatosValidos_EsValido()
    {
        var resultado = await _validator.ValidateAsync(Valido());

        resultado.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_SinContenidoCaja_EsValido()
    {
        var resultado = await _validator.ValidateAsync(Valido() with { ContenidoCaja = null });

        resultado.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_SinPlataforma_FallaEnPlataformaId()
    {
        var resultado = await _validator.ValidateAsync(Valido() with { PlataformaId = 0 });

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DetalleVideojuegoRequest.PlataformaId));
    }

    [Fact]
    public async Task ValidateAsync_ConPlataformaInactivaOInexistente_FallaEnPlataformaId()
    {
        var resultado = await _validator.ValidateAsync(
            Valido() with { PlataformaId = CatalogosDePrueba.PlataformaInactivaOInexistente });

        resultado.Errors.Should().ContainSingle(e =>
            e.PropertyName == nameof(DetalleVideojuegoRequest.PlataformaId) && e.ErrorMessage.Contains("no está activa"));
    }

    [Theory]
    [InlineData("NTSC-U")]
    [InlineData("NTSC-J")]
    [InlineData("PAL")]
    [InlineData("Libre")]
    public async Task ValidateAsync_ConRegionDeLaLista_EsValido(string region)
    {
        var resultado = await _validator.ValidateAsync(Valido() with { Region = region });

        resultado.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("NTSC")]
    [InlineData("pal")]
    public async Task ValidateAsync_ConRegionVaciaOFueraDeLaLista_FallaEnRegion(string region)
    {
        var resultado = await _validator.ValidateAsync(Valido() with { Region = region });

        resultado.Errors.Should().Contain(e => e.PropertyName == nameof(DetalleVideojuegoRequest.Region));
    }

    [Fact]
    public async Task ValidateAsync_ConContenidoCajaDe200Caracteres_EsValido()
    {
        var resultado = await _validator.ValidateAsync(Valido() with { ContenidoCaja = new string('a', 200) });

        resultado.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_ConContenidoCajaDe201Caracteres_FallaEnContenidoCaja()
    {
        var resultado = await _validator.ValidateAsync(Valido() with { ContenidoCaja = new string('a', 201) });

        resultado.Errors.Should().ContainSingle(e => e.PropertyName == nameof(DetalleVideojuegoRequest.ContenidoCaja));
    }
}
