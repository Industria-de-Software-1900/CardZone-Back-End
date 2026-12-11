using Application.Common.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Publicaciones.Services;
using Core.Constants;
using Core.Exceptions;
using FluentAssertions;
using Moq;

namespace CardZone.Tests.Application.Publicaciones;

/// <summary>HU-03.3: similares del mismo juego o plataforma (CA3) con la misma visibilidad del detalle (CA2).</summary>
public class ObtenerPublicacionesSimilaresTests
{
    private static readonly Guid PublicacionId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid DuenoId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid OtroUsuarioId = Guid.Parse("10000000-0000-0000-0000-000000000002");

    private readonly Mock<IDetallePublicacionRepository> _repositoryMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly ObtenerPublicacionesSimilares _useCase;

    public ObtenerPublicacionesSimilaresTests()
    {
        _currentUserMock.Setup(c => c.UsuarioId).Returns(OtroUsuarioId);
        _useCase = new ObtenerPublicacionesSimilares(_repositoryMock.Object, _currentUserMock.Object);
    }

    private void ConCriterio(CriterioSimilaresDto? criterio) =>
        _repositoryMock
            .Setup(r => r.ObtenerCriterioSimilaresAsync(PublicacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(criterio);

    private static CriterioSimilaresDto Criterio(
        string estado = EstadosPublicacion.Activa, short? juegoId = 1, short? plataformaId = null) =>
        new(PublicacionId, DuenoId, estado, juegoId, plataformaId);

    private static PublicacionSimilarDto Similar(int n) => new(
        Guid.Parse($"00000000-0000-0000-0000-{n:D12}"), $"Similar {n}", 100m, "Venta", "NM", null,
        "Tegucigalpa", null, DateTimeOffset.Parse("2026-11-01T00:00:00Z"));

    // ---------- CA3: hasta 6 del mismo juego o plataforma ----------

    [Theory]
    [InlineData((short)1, null)]
    [InlineData(null, (short)2)]
    public async Task EjecutarAsync_ConJuegoOPlataforma_PideMaximoSeisYLasDevuelve(short? juegoId, short? plataformaId)
    {
        var criterio = Criterio(juegoId: juegoId, plataformaId: plataformaId);
        ConCriterio(criterio);
        var similares = Enumerable.Range(2, 6).Select(Similar).ToList();
        _repositoryMock
            .Setup(r => r.ListarSimilaresAsync(criterio, ObtenerPublicacionesSimilares.MaximoSimilares, It.IsAny<CancellationToken>()))
            .ReturnsAsync(similares);

        var resultado = await _useCase.EjecutarAsync(PublicacionId);

        ObtenerPublicacionesSimilares.MaximoSimilares.Should().Be(6);
        resultado.Should().Equal(similares);
    }

    [Fact]
    public async Task EjecutarAsync_SinJuegoNiPlataforma_DevuelveVacioSinConsultar()
    {
        ConCriterio(Criterio(juegoId: null, plataformaId: null));

        var resultado = await _useCase.EjecutarAsync(PublicacionId);

        resultado.Should().BeEmpty();
        _repositoryMock.Verify(r => r.ListarSimilaresAsync(
            It.IsAny<CriterioSimilaresDto>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- CA2: misma visibilidad que el detalle ----------

    [Fact]
    public async Task EjecutarAsync_InexistenteOEliminada_LanzaNotFound()
    {
        ConCriterio(null);

        var accion = () => _useCase.EjecutarAsync(PublicacionId);

        await accion.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task EjecutarAsync_PausadaDeOtro_LanzaNotFound()
    {
        ConCriterio(Criterio(EstadosPublicacion.Pausada));

        var accion = () => _useCase.EjecutarAsync(PublicacionId);

        await accion.Should().ThrowAsync<NotFoundException>();
        _repositoryMock.Verify(r => r.ListarSimilaresAsync(
            It.IsAny<CriterioSimilaresDto>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_PausadaVistaPorSuDueno_DevuelveSimilares()
    {
        _currentUserMock.Setup(c => c.UsuarioId).Returns(DuenoId);
        var criterio = Criterio(EstadosPublicacion.Pausada);
        ConCriterio(criterio);
        _repositoryMock
            .Setup(r => r.ListarSimilaresAsync(criterio, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Similar(2)]);

        var resultado = await _useCase.EjecutarAsync(PublicacionId);

        resultado.Should().ContainSingle();
    }
}
