using Application.Common.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Publicaciones.Services;
using Core.Constants;
using Core.Exceptions;
using FluentAssertions;
using Moq;

namespace CardZone.Tests.Application.Publicaciones;

/// <summary>HU-03.3: detalle del anuncio (CA1), visibilidad (CA2) y conteo de vistas (CA4).</summary>
public class ObtenerDetallePublicacionTests
{
    private static readonly Guid PublicacionId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid DuenoId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid OtroUsuarioId = Guid.Parse("10000000-0000-0000-0000-000000000002");

    private readonly Mock<IDetallePublicacionRepository> _repositoryMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly ObtenerDetallePublicacion _useCase;

    public ObtenerDetallePublicacionTests()
    {
        _useCase = new ObtenerDetallePublicacion(_repositoryMock.Object, _currentUserMock.Object);
    }

    private static DetallePublicacionDto CrearDetalle(string estado = EstadosPublicacion.Activa, int vistas = 7) => new(
        PublicacionId,
        "Charizard Base Set",
        "Holo sin rayones",
        estado,
        new CategoriaPublicacionDto(1, "cartas-tcg", "Cartas TCG", "Carta"),
        "NM",
        "LP",
        1500.00m,
        "VentaTrade",
        ["Efectivo", "Transferencia"],
        ["EnPersona", "Encomienda"],
        80.00m,
        "Tegucigalpa",
        vistas,
        DateTimeOffset.Parse("2026-11-01T00:00:00Z"),
        DateTimeOffset.Parse("2026-11-02T00:00:00Z"),
        [
            new FotoDetalleDto(Guid.NewGuid(), "https://cdn.test/frente.webp", 1, false),
            new FotoDetalleDto(Guid.NewGuid(), "https://cdn.test/reverso.webp", 2, true)
        ],
        new DetalleTcgDto(1, "Pokémon", "Base Set", "4/102", "Inglés", false),
        null,
        new VendedorResumenDto(DuenoId, "ash", "https://cdn.test/ash.webp", 4.75m, 12));

    private void ConPublicacion(DetallePublicacionDto? detalle) =>
        _repositoryMock
            .Setup(r => r.ObtenerDetalleAsync(PublicacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(detalle);

    private void ComoUsuario(Guid? usuarioId) =>
        _currentUserMock.Setup(c => c.UsuarioId).Returns(usuarioId);

    // ---------- CA1: información completa ----------

    [Fact]
    public async Task EjecutarAsync_PublicacionActiva_DevuelveTodaLaInformacion()
    {
        var detalle = CrearDetalle();
        ConPublicacion(detalle);
        ComoUsuario(OtroUsuarioId);

        var resultado = await _useCase.EjecutarAsync(PublicacionId);

        resultado.Should().BeEquivalentTo(detalle, o => o.Excluding(d => d.Vistas));
        resultado.Fotos.Select(f => f.Orden).Should().Equal(1, 2);
        resultado.Categoria.Codigo.Should().Be("cartas-tcg");
        resultado.CondicionDeclarada.Should().Be("NM");
        resultado.CondicionVerificada.Should().Be("LP");
        resultado.MetodosPago.Should().Equal("Efectivo", "Transferencia");
        resultado.TipoEntrega.Should().Equal("EnPersona", "Encomienda");
        resultado.Vendedor.Should().Be(new VendedorResumenDto(DuenoId, "ash", "https://cdn.test/ash.webp", 4.75m, 12));
    }

    // ---------- CA2: 404 y visibilidad de pausadas ----------

    [Fact]
    public async Task EjecutarAsync_InexistenteOEliminada_LanzaNotFound()
    {
        ConPublicacion(null);
        ComoUsuario(OtroUsuarioId);

        var accion = () => _useCase.EjecutarAsync(PublicacionId);

        await accion.Should().ThrowAsync<NotFoundException>();
        _repositoryMock.Verify(r => r.RegistrarVistaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(EstadosPublicacion.Pausada, false)]
    [InlineData(EstadosPublicacion.Pausada, true)]
    [InlineData(EstadosPublicacion.Oculta, false)]
    [InlineData(EstadosPublicacion.Oculta, true)]
    public async Task EjecutarAsync_PausadaUOcultaDeOtro_LanzaNotFoundSinSumarVista(string estado, bool anonimo)
    {
        ConPublicacion(CrearDetalle(estado));
        ComoUsuario(anonimo ? null : OtroUsuarioId);

        var accion = () => _useCase.EjecutarAsync(PublicacionId);

        await accion.Should().ThrowAsync<NotFoundException>();
        _repositoryMock.Verify(r => r.RegistrarVistaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_PausadaVistaPorSuDueno_LaDevuelve()
    {
        ConPublicacion(CrearDetalle(EstadosPublicacion.Pausada));
        ComoUsuario(DuenoId);

        var resultado = await _useCase.EjecutarAsync(PublicacionId);

        resultado.Estado.Should().Be(EstadosPublicacion.Pausada);
    }

    // ---------- CA4: suma una vista ----------

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EjecutarAsync_VistaDeUnVisitante_RegistraLaVistaYLaRefleja(bool anonimo)
    {
        ConPublicacion(CrearDetalle(vistas: 7));
        ComoUsuario(anonimo ? null : OtroUsuarioId);

        var resultado = await _useCase.EjecutarAsync(PublicacionId);

        resultado.Vistas.Should().Be(8);
        _repositoryMock.Verify(r => r.RegistrarVistaAsync(PublicacionId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_VistaDelDueno_NoSumaVista()
    {
        ConPublicacion(CrearDetalle(vistas: 7));
        ComoUsuario(DuenoId);

        var resultado = await _useCase.EjecutarAsync(PublicacionId);

        resultado.Vistas.Should().Be(7);
        _repositoryMock.Verify(r => r.RegistrarVistaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
