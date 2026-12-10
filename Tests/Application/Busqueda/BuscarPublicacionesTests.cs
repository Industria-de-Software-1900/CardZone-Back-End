using Application.Common.DTOs;
using Application.Features.Busqueda.DTOs;
using Application.Features.Busqueda.Interfaces;
using Application.Features.Busqueda.Services;
using Application.Features.Busqueda.Validators;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace CardZone.Tests.Application.Busqueda;

public class BuscarPublicacionesTests
{
    private readonly Mock<IBusquedaPublicacionesReadRepository> _readRepoMock = new();
    private readonly BuscarPublicaciones _useCase;
    private BuscarPublicacionesQuery? _consultaRecibida;

    public BuscarPublicacionesTests()
    {
        _readRepoMock
            .Setup(r => r.BuscarAsync(It.IsAny<BuscarPublicacionesQuery>(), It.IsAny<CancellationToken>()))
            .Callback<BuscarPublicacionesQuery, CancellationToken>((q, _) => _consultaRecibida = q)
            .ReturnsAsync((BuscarPublicacionesQuery q, CancellationToken _) =>
                new PaginadoResponse<ResultadoBusquedaDto>([], q.Pagina, q.Tamano, 0));

        _useCase = new BuscarPublicaciones(new BuscarPublicacionesQueryValidator(), _readRepoMock.Object);
    }

    private BuscarPublicacionesQuery ConsultaRecibida() =>
        _consultaRecibida ?? throw new Xunit.Sdk.XunitException("No se llamó al repositorio.");

    [Fact]
    public async Task EjecutarAsync_SinParametros_UsaRelevanciaPagina1Tamano20()
    {
        await _useCase.EjecutarAsync(new BuscarPublicacionesQuery());

        ConsultaRecibida().Should().BeEquivalentTo(new
        {
            Q = (string?)null,
            Orden = OrdenBusqueda.Relevancia,
            Pagina = 1,
            Tamano = 20,
            SoloVerificados = false
        });
    }

    [Fact]
    public async Task EjecutarAsync_TextosConEspaciosYMayusculas_LosNormalizaAntesDeConsultar()
    {
        await _useCase.EjecutarAsync(new BuscarPublicacionesQuery
        {
            Q = "  charizard holo ",
            Condicion = " NM ",
            Ciudad = "  San Pedro SULA ",
            Orden = " PRECIO_ASC "
        });

        ConsultaRecibida().Should().BeEquivalentTo(new
        {
            Q = "charizard holo",
            Condicion = "NM",
            Ciudad = "san pedro sula",
            Orden = OrdenBusqueda.PrecioAsc
        });
    }

    [Fact]
    public async Task EjecutarAsync_TextosEnBlanco_LosTrataComoAusentes()
    {
        await _useCase.EjecutarAsync(new BuscarPublicacionesQuery { Q = "   ", Ciudad = "", Condicion = " " });

        ConsultaRecibida().Should().BeEquivalentTo(new { Q = (string?)null, Ciudad = (string?)null, Condicion = (string?)null });
    }

    [Theory]
    [InlineData(500, 100, "PrecioMax")]
    [InlineData(-1, null, "PrecioMin")]
    public async Task EjecutarAsync_PreciosInvalidos_LanzaValidation(int? min, int? max, string propiedad)
    {
        var query = new BuscarPublicacionesQuery { PrecioMin = min, PrecioMax = max };

        await VerificarErrorEnAsync(query, propiedad);
    }

    [Theory]
    [InlineData(0, 20, "Pagina")]
    [InlineData(1, 0, "Tamano")]
    [InlineData(1, 51, "Tamano")]
    public async Task EjecutarAsync_PaginacionFueraDeRango_LanzaValidation(int pagina, int tamano, string propiedad)
    {
        await VerificarErrorEnAsync(new BuscarPublicacionesQuery { Pagina = pagina, Tamano = tamano }, propiedad);
    }

    [Fact]
    public async Task EjecutarAsync_OrdenDesconocido_LanzaValidation()
    {
        await VerificarErrorEnAsync(new BuscarPublicacionesQuery { Orden = "popularidad" }, "Orden");
    }

    [Fact]
    public async Task EjecutarAsync_TextoMuyLargo_LanzaValidation()
    {
        await VerificarErrorEnAsync(new BuscarPublicacionesQuery { Q = new string('a', 101) }, "Q");
    }

    [Fact]
    public async Task EjecutarAsync_Tamano50_EsElMaximoPermitido()
    {
        await _useCase.EjecutarAsync(new BuscarPublicacionesQuery { Tamano = 50 });

        ConsultaRecibida().Tamano.Should().Be(50);
    }

    private async Task VerificarErrorEnAsync(BuscarPublicacionesQuery query, string propiedad)
    {
        var accion = () => _useCase.EjecutarAsync(query);

        (await accion.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.PropertyName == propiedad);
        _readRepoMock.Verify(
            r => r.BuscarAsync(It.IsAny<BuscarPublicacionesQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
