using System;

using Application.Common.Interfaces;
using Application.Features.Cuentas.DTOs;
using Application.Features.Cuentas.Services;
using Application.Features.Cuentas.Validators;
using Core.Entities;
using Core.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace CardZone.Tests.Application.Cuentas;

public class AutenticacionTests
{
    private readonly Mock<IIdentityService> _identityMock = new();
    private readonly Mock<IJwtGenerator> _jwtMock = new();
    private readonly Mock<IRefreshTokenRepository> _refreshRepoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    public AutenticacionTests()
    {
        _unitOfWorkMock
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((op, ct) => op(ct));
    }

    [Fact]
    public async Task Login_ConCredencialesValidas_DebeRetornarAccessYRefreshTokenYGuardarHash()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var expiraAccess = DateTimeOffset.UtcNow.AddMinutes(15);
        var usuarioAuth = new UsuarioAutenticadoDto(userId, "PokeMaster99", "pokemaster@cardzone.test", ["Vendedor", "Comprador"]);

        _identityMock
            .Setup(i => i.AutenticarAsync("pokemaster@cardzone.test", "Password123", It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioAuth);

        _jwtMock
            .Setup(j => j.GenerarAccessToken(userId, "PokeMaster99", usuarioAuth.Roles))
            .Returns(new TokenGeneradoDto("jwt.access.token", expiraAccess));

        _jwtMock
            .Setup(j => j.GenerarRefreshToken())
            .Returns(new RefreshTokenGeneradoDto("refresh_plano_abc", "hash_sha256_abc", TimeSpan.FromDays(7)));

        var useCase = new IniciarSesion(
            _identityMock.Object,
            _jwtMock.Object,
            _refreshRepoMock.Object,
            _unitOfWorkMock.Object,
            new LoginRequestValidator());

        // Act
        var resultado = await useCase.EjecutarAsync(new LoginRequest("pokemaster@cardzone.test", "Password123"), "Android-App");

        // Assert
        resultado.AccessToken.Should().Be("jwt.access.token");
        resultado.RefreshToken.Should().Be("refresh_plano_abc");
        resultado.AccessTokenExpiraEn.Should().Be(expiraAccess);

        _refreshRepoMock.Verify(
            r => r.AgregarAsync(
                It.Is<TokenRefresh>(t => t.UsuarioId == userId && t.TokenHash == "hash_sha256_abc" && t.Dispositivo == "Android-App"),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Login_ConContrasenaErronea_DebeLanzarUnauthorizedExceptionSinRevelarCausa()
    {
        // Arrange
        _identityMock
            .Setup(i => i.AutenticarAsync("PokeMaster99", "ClaveIncorrecta1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((UsuarioAutenticadoDto?)null);

        var useCase = new IniciarSesion(
            _identityMock.Object,
            _jwtMock.Object,
            _refreshRepoMock.Object,
            _unitOfWorkMock.Object,
            new LoginRequestValidator());

        // Act
        var act = () => useCase.EjecutarAsync(new LoginRequest("PokeMaster99", "ClaveIncorrecta1"));

        // Assert
        var ex = await act.Should().ThrowAsync<UnauthorizedException>();
        ex.Which.Message.Should().Be("Credenciales inválidas.");
        _refreshRepoMock.Verify(r => r.AgregarAsync(It.IsAny<TokenRefresh>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Login_ConCuentaBloqueadaTras5Intentos_DebeRechazarCon401()
    {
        // Arrange: tras 5 intentos fallidos, AutenticarAsync devuelve null durante los 15 min de lockout
        _identityMock
            .Setup(i => i.AutenticarAsync("usuario_bloqueado", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UsuarioAutenticadoDto?)null);

        var useCase = new IniciarSesion(
            _identityMock.Object,
            _jwtMock.Object,
            _refreshRepoMock.Object,
            _unitOfWorkMock.Object,
            new LoginRequestValidator());

        // Act
        var act = () => useCase.EjecutarAsync(new LoginRequest("usuario_bloqueado", "Password123"));

        // Assert
        await act.Should().ThrowAsync<UnauthorizedException>();
        _jwtMock.Verify(j => j.GenerarAccessToken(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>()), Times.Never);
    }

    [Fact]
    public async Task Refresh_ConTokenRevocado_DebeLanzarUnauthorizedExceptionYRevocarSesionesActivas()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var tokenRevocado = TokenRefresh.Crear(userId, "hash_revocado", TimeSpan.FromDays(7));
        tokenRevocado.Revocar();

        _jwtMock.Setup(j => j.CalcularHashRefreshToken("token_plano_revocado")).Returns("hash_revocado");
        _refreshRepoMock.Setup(r => r.ObtenerPorHashAsync("hash_revocado", It.IsAny<CancellationToken>()))
            .ReturnsAsync(tokenRevocado);

        var useCase = new RefrescarToken(
            _refreshRepoMock.Object,
            _identityMock.Object,
            _jwtMock.Object,
            _unitOfWorkMock.Object,
            new RefreshTokenRequestValidator());

        // Act
        var act = () => useCase.EjecutarAsync(new RefreshTokenRequest("token_plano_revocado"));

        // Assert
        await act.Should().ThrowAsync<UnauthorizedException>();
        _refreshRepoMock.Verify(r => r.RevocarTodosPorUsuarioAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}