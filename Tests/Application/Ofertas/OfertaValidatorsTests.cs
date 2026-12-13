using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Validators;
using FluentAssertions;

namespace CardZone.Tests.Application.Ofertas;

/// <summary>HU-07.2: el monto debe ser mayor que cero y la publicación es obligatoria.</summary>
public class OfertaValidatorsTests
{
    [Fact]
    public void CrearOferta_DatosValidos_EsValido()
    {
        // Act
        var resultado = new CrearOfertaRequestValidator().Validate(new CrearOfertaRequest(Guid.NewGuid(), 10m));

        // Assert
        resultado.IsValid.Should().BeTrue();
    }

    [Fact]
    public void CrearOferta_SinPublicacionYMontoCero_DaErrorEnAmbos()
    {
        // Act
        var resultado = new CrearOfertaRequestValidator().Validate(new CrearOfertaRequest(Guid.Empty, 0m));

        // Assert
        resultado.Errors.Select(e => e.PropertyName).Should().BeEquivalentTo("PublicacionId", "Monto");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void MontoOferta_NoPositivo_EsInvalido(decimal monto)
    {
        // Act
        var resultado = new MontoOfertaRequestValidator().Validate(new MontoOfertaRequest(monto));

        // Assert
        resultado.Errors.Should().ContainSingle(e => e.PropertyName == "Monto");
    }
}
