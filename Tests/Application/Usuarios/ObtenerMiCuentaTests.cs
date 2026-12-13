using Application.Common.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Usuarios.DTOs;
using Application.Features.Usuarios.Services;
using Core.Enums;
using Core.Exceptions;
using FluentAssertions;
using Moq;

namespace CardZone.Tests.Application.Usuarios;

public class ObtenerMiCuentaTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000020");

    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IIdentityService> _identityMock = new();
    private readonly Mock<ICupoPublicacionesReadRepository> _cupoRepoMock = new();
    private readonly ObtenerMiCuenta _useCase;

    public ObtenerMiCuentaTests()
    {
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(UsuarioId);
        _identityMock
            .Setup(i => i.ObtenerPorIdAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UsuarioAutenticadoDto(UsuarioId, "coleccionista", "coleccionista@cardzone.hn", ["Comprador"]));

        _useCase = new ObtenerMiCuenta(_currentUserMock.Object, _identityMock.Object, _cupoRepoMock.Object);
    }

    private void ConCupo(PlanUsuario plan, int activas) =>
        _cupoRepoMock
            .Setup(r => r.ObtenerCupoAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CupoPublicacionesDto(plan, activas));

    [Fact]
    public async Task EjecutarAsync_PlanGratisConUnaActiva_DevuelvePlanYUnaRestante()
    {
        ConCupo(PlanUsuario.Gratis, activas: 1);

        var cuenta = await _useCase.EjecutarAsync();

        cuenta.Should().Be(new MiCuentaResponse(
            UsuarioId, "coleccionista", "coleccionista@cardzone.hn", null, "Gratis", 1, 1));
    }

    [Fact]
    public async Task EjecutarAsync_PlanProConActivas_DevuelveRestantesNull()
    {
        ConCupo(PlanUsuario.Pro, activas: 7);

        var cuenta = await _useCase.EjecutarAsync();

        cuenta.Plan.Should().Be("Pro");
        cuenta.PublicacionesActivas.Should().Be(7);
        cuenta.PublicacionesActivasRestantes.Should().BeNull();
    }

    [Fact]
    public async Task EjecutarAsync_UsuarioInexistente_LanzaUnauthorized()
    {
        _identityMock
            .Setup(i => i.ObtenerPorIdAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UsuarioAutenticadoDto?)null);

        var accion = () => _useCase.EjecutarAsync();

        await accion.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task EjecutarAsync_ConFotoDePerfil_DevuelveSuUrl()
    {
        const string fotoUrl = "https://pub-cardzone.r2.dev/perfiles/foto.webp";
        _identityMock
            .Setup(i => i.ObtenerPorIdAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UsuarioAutenticadoDto(UsuarioId, "coleccionista", "coleccionista@cardzone.hn", ["Comprador"], fotoUrl));
        ConCupo(PlanUsuario.Gratis, activas: 0);

        var cuenta = await _useCase.EjecutarAsync();

        cuenta.FotoUrl.Should().Be(fotoUrl);
    }
}
