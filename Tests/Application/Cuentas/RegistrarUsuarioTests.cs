using Application.Common.Interfaces;
using Application.Features.Cards.Validators;
using Application.Features.Cuentas.Services;
using Core.Exceptions;
using FluentAssertions;
using FluentValidation;
using Moq;
using Xunit;

namespace CardZone.Tests.Application.Cuentas;

public class RegistrarUsuarioTests
{
    private readonly Mock<IIdentityService> _identityMock;
    private readonly Mock<IVerificationService> _verificationMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly RegistroRequestValidator _validator;
    private readonly RegistrarUsuario _useCase;

    public RegistrarUsuarioTests()
    {
        _identityMock = new Mock<IIdentityService>();
        _verificationMock = new Mock<IVerificationService>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _validator = new RegistroRequestValidator();

        // Ejecuta el delegado de transacción directamente en memoria para pruebas unitarias
        _unitOfWorkMock
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((op, ct) => op(ct));

        _useCase = new RegistrarUsuario(
            _identityMock.Object,
            _verificationMock.Object,
            _unitOfWorkMock.Object,
            _validator);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosValidos_DebeCrearUsuarioConRolCompradorYEnviarCodigo()
    {
        // Arrange
        var usuarioIdEsperado = Guid.NewGuid();
        var request = new RegistroRequest("duelista_hn", "duelista@cardzone.hn", "ClaveSegura1", "Tegucigalpa");

        _identityMock.Setup(i => i.ExisteNombreUsuarioAsync("duelista_hn", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _identityMock.Setup(i => i.ExisteCorreoAsync("duelista@cardzone.hn", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _identityMock.Setup(i => i.CrearUsuarioConRolAsync(
                "duelista_hn", "duelista@cardzone.hn", "ClaveSegura1", "Tegucigalpa", "Comprador", It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, usuarioIdEsperado, Array.Empty<string>()));

        // Act
        var response = await _useCase.EjecutarAsync(request);

        // Assert
        response.Id.Should().Be(usuarioIdEsperado);
        _verificationMock.Verify(
            v => v.GenerarYEnviarCodigoCorreoAsync(usuarioIdEsperado, "duelista@cardzone.hn", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConCorreoDuplicado_DebeLanzarConflictExceptionIndicandoCorreo()
    {
        // Arrange
        var request = new RegistroRequest("nuevo_user", "repetido@cardzone.hn", "ClaveSegura1", "San Pedro Sula");

        _identityMock.Setup(i => i.ExisteNombreUsuarioAsync("nuevo_user", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _identityMock.Setup(i => i.ExisteCorreoAsync("repetido@cardzone.hn", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var act = () => _useCase.EjecutarAsync(request);

        // Assert
        var ex = await act.Should().ThrowAsync<ConflictException>();
        ex.Which.Campo.Should().Be("correo");

        _identityMock.Verify(
            i => i.CrearUsuarioConRolAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _verificationMock.Verify(
            v => v.GenerarYEnviarCodigoCorreoAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConUsuarioDuplicado_DebeLanzarConflictExceptionIndicandoUsuario()
    {
        // Arrange
        var request = new RegistroRequest("duelista_hn", "nuevo@cardzone.hn", "ClaveSegura1", "Comayagüela");

        _identityMock.Setup(i => i.ExisteNombreUsuarioAsync("duelista_hn", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var act = () => _useCase.EjecutarAsync(request);

        // Assert
        var ex = await act.Should().ThrowAsync<ConflictException>();
        ex.Which.Campo.Should().Be("usuario");
    }

    [Theory]
    [InlineData("abc1234")]        // Menos de 8 caracteres
    [InlineData("password123")]    // Sin mayúscula
    [InlineData("PasswordSinNum")] // Sin número
    public async Task EjecutarAsync_ConContrasenaDebil_DebeLanzarValidationException(string contrasenaDebil)
    {
        // Arrange
        var request = new RegistroRequest("jugador_tcg", "jugador@cardzone.hn", contrasenaDebil, "Tegucigalpa");

        // Act
        var act = () => _useCase.EjecutarAsync(request);

        // Assert
        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().Contain(e => e.PropertyName == "contraseña");
    }
}