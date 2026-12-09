using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Publicaciones.Services;
using Application.Features.Publicaciones.Validators;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace CardZone.Tests.Application.Publicaciones;

public class ListarMisPublicacionesTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000040");

    private readonly Mock<IMisPublicacionesReadRepository> _readRepoMock = new();
    private readonly ListarMisPublicaciones _useCase;

    public ListarMisPublicacionesTests()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(UsuarioId);

        _readRepoMock
            .Setup(r => r.ListarAsync(It.IsAny<Guid>(), It.IsAny<MisPublicacionesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, MisPublicacionesQuery q, CancellationToken _) =>
                new PaginadoResponse<MiPublicacionResumenDto>([], q.Pagina, q.TamanoPagina, 0));

        _useCase = new ListarMisPublicaciones(new MisPublicacionesQueryValidator(), _readRepoMock.Object, currentUser.Object);
    }

    [Fact]
    public async Task EjecutarAsync_SinFiltros_ConsultaDelUsuarioConPaginaPorDefecto()
    {
        var resultado = await _useCase.EjecutarAsync(new MisPublicacionesQuery());

        resultado.Pagina.Should().Be(1);
        resultado.TamanoPagina.Should().Be(20);
        _readRepoMock.Verify(r => r.ListarAsync(
            UsuarioId,
            It.Is<MisPublicacionesQuery>(q => q.Estado == null && q.Pagina == 1 && q.TamanoPagina == 20),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_FiltroPausada_PasaElEstadoAlRepositorio()
    {
        await _useCase.EjecutarAsync(new MisPublicacionesQuery { Estado = "Pausada", Pagina = 2, TamanoPagina = 10 });

        _readRepoMock.Verify(r => r.ListarAsync(
            UsuarioId,
            It.Is<MisPublicacionesQuery>(q => q.Estado == "Pausada" && q.Pagina == 2 && q.TamanoPagina == 10),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("Eliminada", 1, 20, "Estado")]
    [InlineData("activa", 1, 20, "Estado")]
    [InlineData(null, 0, 20, "Pagina")]
    [InlineData(null, 1, 0, "TamanoPagina")]
    [InlineData(null, 1, 51, "TamanoPagina")]
    public async Task EjecutarAsync_FiltrosInvalidos_LanzaValidationSinConsultar(
        string? estado, int pagina, int tamano, string propiedad)
    {
        var query = new MisPublicacionesQuery { Estado = estado, Pagina = pagina, TamanoPagina = tamano };

        var accion = () => _useCase.EjecutarAsync(query);

        (await accion.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.PropertyName == propiedad);
        _readRepoMock.Verify(r => r.ListarAsync(It.IsAny<Guid>(), It.IsAny<MisPublicacionesQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
