using System.Security.Claims;
using API.Authorization;
using Application.Common.Interfaces;
using Application.Features.Verificacion.DTOs;
using Application.Features.Verificacion.Interfaces;
using Application.Features.Verificacion.Services;
using Application.Features.Verificacion.Validators;
using Core.Entities;
using Core.Exceptions;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Xunit;

namespace CardZone.Tests.Application.Verificacion;

public class VerificarContactoTests
{
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IVerificacionContactoRepository> _repoMock = new();
    private readonly Mock<IServicioCorreo> _correoMock = new();
    private readonly Mock<IServicioSms> _smsMock = new();
    private readonly IHasherCodigoVerificacion _hasher = new HasherCodigoVerificacion();
    private readonly FakeTimeProvider _fakeTime = new(new DateTimeOffset(2026, 12, 1, 20, 0, 0, TimeSpan.Zero));

    private VerificarContacto CrearCasoDeUso()
    {
        IEstrategiaEnvioVerificacion[] estrategias =
        [
            new EstrategiaEnvioCorreo(_correoMock.Object),
            new EstrategiaEnvioTelefono(_smsMock.Object)
        ];

        return new VerificarContacto(
            _currentUserMock.Object,
            _repoMock.Object,
            _hasher,
            estrategias,
            new ConfirmarCodigoVerificacionRequestValidator(),
            _fakeTime);
    }

    [Fact]
    public async Task EnviarCodigo_DebeGenerarCodigo6DigitosConExpiracion10MinutosYRespetarCooldown1Minuto()
    {
        var usuarioId = Guid.NewGuid();
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);
        _repoMock.Setup(r => r.ObtenerEstadoContactoAsync(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EstadoContactoUsuario(usuarioId, "usuario2@cardzone.test", false, "+504 9000-0008", false));

        CodigoVerificacion? codigoGuardado = null;
        _repoMock.Setup(r => r.GuardarNuevoCodigoAsync(It.IsAny<CodigoVerificacion>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .Callback<CodigoVerificacion, DateTimeOffset, CancellationToken>((c, _, _) => codigoGuardado = c)
            .Returns(Task.CompletedTask);

        var sut = CrearCasoDeUso();
        var respuesta = await sut.EnviarCodigoAsync("telefono", null);

        respuesta.Canal.Should().Be("Telefono");
        respuesta.ExpiraEn.Should().Be(_fakeTime.GetUtcNow().AddMinutes(10));
        codigoGuardado.Should().NotBeNull();
        codigoGuardado!.Intentos.Should().Be(0);
        _smsMock.Verify(s => s.EnviarSmsAsync("+504 9000-0008", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);

        // Intento de reenvío a los 30 segundos -> debe fallar con 429 (TooManyRequestsException)
        _fakeTime.Advance(TimeSpan.FromSeconds(30));
        _repoMock.Setup(r => r.ObtenerUltimoCodigoAsync(usuarioId, "Telefono", It.IsAny<CancellationToken>()))
            .ReturnsAsync(codigoGuardado);

        var reenvioRapido = () => sut.EnviarCodigoAsync("telefono", null);
        await reenvioRapido.Should().ThrowAsync<TooManyRequestsException>()
            .Where(ex => ex.SegundosRestantes == 30);
    }

    [Fact]
    public async Task ConfirmarCodigo_CodigoCorrecto_DebeMarcarCanalComoVerificado()
    {
        var usuarioId = Guid.NewGuid();
        var ahora = _fakeTime.GetUtcNow();
        var registro = CodigoVerificacion.CrearParaCorreo(
            usuarioId,
            _hasher.Hashear("482910"),
            ahora.AddMinutes(-2),
            minutosVigencia: 10);

        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);
        _repoMock.Setup(r => r.ObtenerEstadoContactoAsync(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EstadoContactoUsuario(usuarioId, "usuario2@cardzone.test", false, "+504 9000-0008", false));
        _repoMock.Setup(r => r.ObtenerUltimoCodigoAsync(usuarioId, "Correo", It.IsAny<CancellationToken>()))
            .ReturnsAsync(registro);

        var sut = CrearCasoDeUso();
        var resultado = await sut.ConfirmarCodigoAsync("correo", new ConfirmarCodigoVerificacionRequest("482910"));

        resultado.Verificado.Should().BeTrue();
        resultado.CorreoVerificado.Should().BeTrue();
        resultado.TelefonoVerificado.Should().BeFalse();
        resultado.PuedePublicarYComprar.Should().BeFalse();
        _repoMock.Verify(r => r.ConfirmarCanalAsync(registro, ahora, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConfirmarCodigo_CodigoVencido_DebeRechazarYNoVerificar()
    {
        var usuarioId = Guid.NewGuid();
        var ahora = _fakeTime.GetUtcNow();
        var registroVencido = CodigoVerificacion.CrearParaCorreo(
            usuarioId,
            _hasher.Hashear("123456"),
            ahora.AddMinutes(-11),
            minutosVigencia: 10); // Expira en ahora - 1 min

        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);
        _repoMock.Setup(r => r.ObtenerEstadoContactoAsync(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EstadoContactoUsuario(usuarioId, "usuario2@cardzone.test", false, null, false));
        _repoMock.Setup(r => r.ObtenerUltimoCodigoAsync(usuarioId, "Correo", It.IsAny<CancellationToken>()))
            .ReturnsAsync(registroVencido);

        var sut = CrearCasoDeUso();
        var act = () => sut.ConfirmarCodigoAsync("correo", new ConfirmarCodigoVerificacionRequest("123456"));

        await act.Should().ThrowAsync<DomainException>().WithMessage("*expirado*");
        _repoMock.Verify(r => r.ConfirmarCanalAsync(It.IsAny<CodigoVerificacion>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmarCodigo_DemasiadosIntentos_DebeBloquearAlQuintoIntento()
    {
        var usuarioId = Guid.NewGuid();
        var ahora = _fakeTime.GetUtcNow();
        var registro = CodigoVerificacion.CrearParaTelefono(
            usuarioId,
            _hasher.Hashear("999999"),
            ahora.AddMinutes(-1),
            minutosVigencia: 10);

        for (var i = 0; i < 4; i++)
        {
            registro.RegistrarIntentoFallido();
        }

        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);
        _repoMock.Setup(r => r.ObtenerEstadoContactoAsync(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EstadoContactoUsuario(usuarioId, "usuario2@cardzone.test", true, "+504 9000-0008", false));
        _repoMock.Setup(r => r.ObtenerUltimoCodigoAsync(usuarioId, "Telefono", It.IsAny<CancellationToken>()))
            .ReturnsAsync(registro);
        _repoMock.Setup(r => r.IncrementarIntentoFallidoAsync(registro, It.IsAny<CancellationToken>()))
            .Callback<CodigoVerificacion, CancellationToken>((c, _) => c.RegistrarIntentoFallido())
            .Returns(Task.CompletedTask);

        var sut = CrearCasoDeUso();

        // 5to intento fallido
        var quintoFallo = () => sut.ConfirmarCodigoAsync("telefono", new ConfirmarCodigoVerificacionRequest("000000"));
        await quintoFallo.Should().ThrowAsync<DomainException>().WithMessage("*agotado los 5 intentos*");
        registro.Intentos.Should().Be(5);

        // 6to intento (incluso con el código correcto) debe rechazarse sin superar intentos = 5
        var sextoIntento = () => sut.ConfirmarCodigoAsync("telefono", new ConfirmarCodigoVerificacionRequest("999999"));
        await sextoIntento.Should().ThrowAsync<DomainException>().WithMessage("*máximo de 5 intentos*");
        _repoMock.Verify(r => r.ConfirmarCanalAsync(It.IsAny<CodigoVerificacion>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    [InlineData(true, true, true)]
    public async Task PoliticaContactoVerificado_DebeAutorizarSoloCuandoAmbosCanalesEstanVerificados(
        bool correoOk, bool telefonoOk, bool debeAutorizar)
    {
        var usuarioId = Guid.NewGuid();
        _repoMock.Setup(r => r.ObtenerEstadoContactoAsync(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EstadoContactoUsuario(usuarioId, "test@cardzone.test", correoOk, "+504 9000-0000", telefonoOk));

        var requirement = new ContactoVerificadoRequirement();
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, usuarioId.ToString())], "Bearer"));
        var authContext = new AuthorizationHandlerContext([requirement], user, null);

        var handler = new ContactoVerificadoHandler(_repoMock.Object);
        await handler.HandleAsync(authContext);

        authContext.HasSucceeded.Should().Be(debeAutorizar);
    }
}