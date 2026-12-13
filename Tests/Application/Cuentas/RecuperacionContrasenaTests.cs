using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Features.Cuentas.DTOs;
using Application.Features.Cuentas.Services;
using Application.Features.Cuentas.Validators;
using Core.Events;
using Core.Exceptions;
using Infrastructure.Identity;
using FluentAssertions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Xunit;

namespace CardZone.Tests.Application.Cuentas;

public class RecuperacionContrasenaTests
{
    private readonly Mock<IIdentityService> _identityMock = new();
    private readonly Mock<IServicioCorreo> _correoMock = new();
    private readonly Mock<IRefreshTokenRepository> _refreshRepoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IPublicadorEventos> _eventosMock = new();
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
    private readonly IOptions<RecuperacionContrasenaOptions> _options;

    public RecuperacionContrasenaTests()
    {
        _options = Options.Create(new RecuperacionContrasenaOptions
        {
            FrontendBaseUrl = "https://cardzone.hn"
        });
    }

    [Fact]
    public async Task Recuperar_ConCorreoExistente_DebeEnviarEnlaceConToken()
    {
        _identityMock
            .Setup(i => i.GenerarTokenRestablecimientoAsync("pokemaster@cardzone.test", It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, "PokeMaster99", "token_url_seguro_123"));

        var useCase = new SolicitarRecuperacionContrasena(
            _identityMock.Object,
            _correoMock.Object,
            _options,
            new RecuperarContrasenaRequestValidator());

        await useCase.EjecutarAsync(new RecuperarContrasenaRequest("pokemaster@cardzone.test"));

        _correoMock.Verify(c => c.EnviarRecuperacionContrasenaAsync(
            "pokemaster@cardzone.test",
            "PokeMaster99",
            "https://cardzone.hn/restablecer-contrasena?correo=pokemaster%40cardzone.test&token=token_url_seguro_123",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Recuperar_ConCorreoInexistente_NoDebeEnviarCorreoYDebeCompletarSinError()
    {
        _identityMock
            .Setup(i => i.GenerarTokenRestablecimientoAsync("noexiste@cardzone.test", It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, string.Empty, string.Empty));

        var useCase = new SolicitarRecuperacionContrasena(
            _identityMock.Object,
            _correoMock.Object,
            _options,
            new RecuperarContrasenaRequestValidator());

        var act = () => useCase.EjecutarAsync(new RecuperarContrasenaRequest("noexiste@cardzone.test"));

        await act.Should().NotThrowAsync();
        _correoMock.Verify(c => c.EnviarRecuperacionContrasenaAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Restablecer_ConTokenValido_DebeCambiarClaveYRevocarTodosLosRefreshTokens()
    {
        var userId = Guid.NewGuid();
        _identityMock
            .Setup(i => i.RestablecerContrasenaAsync("pokemaster@cardzone.test", "token_valido", "NuevaClave123", It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, userId, Array.Empty<string>()));

        var useCase = new RestablecerContrasena(
            _identityMock.Object,
            _refreshRepoMock.Object,
            _unitOfWorkMock.Object,
            new RestablecerContrasenaRequestValidator(),
            _eventosMock.Object,
            new FakeTimeProvider(Ahora));

        await useCase.EjecutarAsync(new RestablecerContrasenaRequest("pokemaster@cardzone.test", "token_valido", "NuevaClave123"));

        _refreshRepoMock.Verify(r => r.RevocarTodosPorUsuarioAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        // HU-14.1: aviso de seguridad obligatorio
        _eventosMock.Verify(e => e.PublicarAsync(new ContrasenaRestablecida(userId, Ahora), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("token_vencido")]
    [InlineData("token_reutilizado")]
    public async Task Restablecer_ConTokenVencidoOReutilizado_DebeFallarYNoRevocarTokens(string tokenInvalido)
    {
        _identityMock
            .Setup(i => i.RestablecerContrasenaAsync("pokemaster@cardzone.test", tokenInvalido, "NuevaClave123", It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, Guid.Empty, new[] { "El enlace de restablecimiento es inválido o ha expirado." }));

        var useCase = new RestablecerContrasena(
            _identityMock.Object,
            _refreshRepoMock.Object,
            _unitOfWorkMock.Object,
            new RestablecerContrasenaRequestValidator(),
            _eventosMock.Object,
            new FakeTimeProvider(Ahora));

        var act = () => useCase.EjecutarAsync(
            new RestablecerContrasenaRequest("pokemaster@cardzone.test", tokenInvalido, "NuevaClave123"));

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*inválido o ha expirado*");

        _refreshRepoMock.Verify(r => r.RevocarTodosPorUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _eventosMock.Verify(e => e.PublicarAsync(It.IsAny<ContrasenaRestablecida>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task IdentityProvider_DebeAceptarTokenValidoYRechazarReutilizadoYVencido()
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = "PokeMaster99",
            Email = "pokemaster@cardzone.test",
            SecurityStamp = Guid.NewGuid().ToString("N")
        };

        var storeMock = new Mock<IUserSecurityStampStore<ApplicationUser>>();
        storeMock.Setup(s => s.GetUserIdAsync(user, It.IsAny<CancellationToken>())).ReturnsAsync(user.Id.ToString());
        storeMock.Setup(s => s.GetUserNameAsync(user, It.IsAny<CancellationToken>())).ReturnsAsync(user.UserName);
        storeMock.Setup(s => s.GetSecurityStampAsync(user, It.IsAny<CancellationToken>())).ReturnsAsync(() => user.SecurityStamp);
        storeMock.Setup(s => s.SetSecurityStampAsync(user, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<ApplicationUser, string, CancellationToken>((u, stamp, _) => u.SecurityStamp = stamp)
            .Returns(Task.CompletedTask);

        var dataProtectionProvider = new EphemeralDataProtectionProvider();
        var tokenOptions = Options.Create(new DataProtectionTokenProviderOptions
        {
            TokenLifespan = TimeSpan.FromMilliseconds(150)
        });

        var provider = new DataProtectorTokenProvider<ApplicationUser>(
            dataProtectionProvider,
            tokenOptions,
            NullLogger<DataProtectorTokenProvider<ApplicationUser>>.Instance);

        var identityOptions = Options.Create(new IdentityOptions());
        identityOptions.Value.Tokens.PasswordResetTokenProvider = TokenOptions.DefaultProvider;

        var userManager = new UserManager<ApplicationUser>(
            storeMock.Object,
            identityOptions,
            new PasswordHasher<ApplicationUser>(),
            [],
            [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<ApplicationUser>>.Instance);

        userManager.RegisterTokenProvider(TokenOptions.DefaultProvider, provider);

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var validoAntesDeUsar = await userManager.VerifyUserTokenAsync(
            user, TokenOptions.DefaultProvider, UserManager<ApplicationUser>.ResetPasswordTokenPurpose, token);
        validoAntesDeUsar.Should().BeTrue();

        await userManager.UpdateSecurityStampAsync(user);
        var validoAlReutilizar = await userManager.VerifyUserTokenAsync(
            user, TokenOptions.DefaultProvider, UserManager<ApplicationUser>.ResetPasswordTokenPurpose, token);
        validoAlReutilizar.Should().BeFalse();

        var tokenParaVencer = await userManager.GeneratePasswordResetTokenAsync(user);
        await Task.Delay(250);
        var validoTrasVencer = await userManager.VerifyUserTokenAsync(
            user, TokenOptions.DefaultProvider, UserManager<ApplicationUser>.ResetPasswordTokenPurpose, tokenParaVencer);
        validoTrasVencer.Should().BeFalse();
    }
}
