using Application.Common.Interfaces;
using Application.Features.Dispositivos.DTOs;
using Application.Features.Dispositivos.Services;
using Application.Features.Dispositivos.Validators;
using Application.Features.Notificaciones.Interfaces;
using Core.Entities;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Dispositivos;

/// <summary>HU-14.2: registrar y quitar el token de Firebase de un teléfono.</summary>
public class DispositivosTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    private static readonly Guid OtroUsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000002");
    private static readonly DateTimeOffset Antes = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);
    private const string Token = "fcm-token-de-prueba";

    private readonly Mock<IDispositivoRepository> _repo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly GestionarDispositivos _servicio;

    public DispositivosTests()
    {
        _currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(UsuarioId);
        _servicio = new GestionarDispositivos(
            new RegistrarDispositivoRequestValidator(), new QuitarDispositivoRequestValidator(),
            _repo.Object, _unitOfWork.Object, _currentUser.Object, new FakeTimeProvider(Ahora));
    }

    [Fact]
    public async Task Registrar_TokenNuevo_LoGuardaConPlataformaNormalizada()
    {
        DispositivoUsuario? guardado = null;
        _repo.Setup(r => r.Agregar(It.IsAny<DispositivoUsuario>())).Callback<DispositivoUsuario>(d => guardado = d);

        await _servicio.RegistrarAsync(new RegistrarDispositivoRequest($"  {Token}  ", "ios"));

        guardado.Should().NotBeNull();
        guardado!.UsuarioId.Should().Be(UsuarioId);
        guardado.Token.Should().Be(Token);
        guardado.Plataforma.Should().Be("iOS");
        guardado.UltimaVezVisto.Should().Be(Ahora);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Registrar_TokenYaRegistradoDelMismoUsuario_ActualizaLaFechaSinDuplicar()
    {
        var existente = DispositivoUsuario.Crear(UsuarioId, Token, "Android", Antes);
        _repo.Setup(r => r.ObtenerPorTokenAsync(Token, It.IsAny<CancellationToken>())).ReturnsAsync(existente);

        await _servicio.RegistrarAsync(new RegistrarDispositivoRequest(Token, "Android"));

        existente.UltimaVezVisto.Should().Be(Ahora);
        _repo.Verify(r => r.Agregar(It.IsAny<DispositivoUsuario>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Registrar_TokenQueEraDeOtraCuenta_PasaAlUsuarioActual()
    {
        var existente = DispositivoUsuario.Crear(OtroUsuarioId, Token, "Android", Antes);
        _repo.Setup(r => r.ObtenerPorTokenAsync(Token, It.IsAny<CancellationToken>())).ReturnsAsync(existente);

        await _servicio.RegistrarAsync(new RegistrarDispositivoRequest(Token, "Android"));

        existente.UsuarioId.Should().Be(UsuarioId);
        _repo.Verify(r => r.Agregar(It.IsAny<DispositivoUsuario>()), Times.Never);
    }

    [Theory]
    [InlineData("", "Android")]
    [InlineData("   ", "Android")]
    [InlineData(Token, "Windows")]
    [InlineData(Token, "")]
    public async Task Registrar_DatosInvalidos_LanzaValidacion(string token, string plataforma)
    {
        var accion = () => _servicio.RegistrarAsync(new RegistrarDispositivoRequest(token, plataforma));

        await accion.Should().ThrowAsync<ValidationException>();
        _repo.Verify(r => r.Agregar(It.IsAny<DispositivoUsuario>()), Times.Never);
    }

    [Fact]
    public async Task Registrar_TokenMasLargoQueLaColumna_LanzaValidacion()
    {
        var accion = () => _servicio.RegistrarAsync(
            new RegistrarDispositivoRequest(new string('t', DispositivoUsuario.TokenMaximo + 1), "Android"));

        await accion.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Quitar_TokenPropio_LoElimina()
    {
        var existente = DispositivoUsuario.Crear(UsuarioId, Token, "Android", Antes);
        _repo.Setup(r => r.ObtenerPorTokenAsync(Token, It.IsAny<CancellationToken>())).ReturnsAsync(existente);

        await _servicio.QuitarAsync(new QuitarDispositivoRequest(Token));

        _repo.Verify(r => r.Eliminar(existente), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Quitar_TokenDeOtroUsuario_NoHaceNada()
    {
        var ajeno = DispositivoUsuario.Crear(OtroUsuarioId, Token, "Android", Antes);
        _repo.Setup(r => r.ObtenerPorTokenAsync(Token, It.IsAny<CancellationToken>())).ReturnsAsync(ajeno);

        await _servicio.QuitarAsync(new QuitarDispositivoRequest(Token));

        _repo.Verify(r => r.Eliminar(It.IsAny<DispositivoUsuario>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Quitar_TokenInexistente_EsIdempotente()
    {
        _repo.Setup(r => r.ObtenerPorTokenAsync(Token, It.IsAny<CancellationToken>())).ReturnsAsync((DispositivoUsuario?)null);

        await _servicio.QuitarAsync(new QuitarDispositivoRequest(Token));

        _repo.Verify(r => r.Eliminar(It.IsAny<DispositivoUsuario>()), Times.Never);
    }

    [Fact]
    public async Task Quitar_SinToken_LanzaValidacion()
    {
        var accion = () => _servicio.QuitarAsync(new QuitarDispositivoRequest(""));

        await accion.Should().ThrowAsync<ValidationException>();
    }
}
