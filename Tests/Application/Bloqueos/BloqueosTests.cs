using Application.Common.Interfaces;
using Application.Features.Bloqueos.DTOs;
using Application.Features.Bloqueos.Interfaces;
using Application.Features.Bloqueos.Services;
using Application.Features.Bloqueos.Validators;
using Core.Entities;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Bloqueos;

/// <summary>HU-07.3: bloquear y desbloquear (idempotentes) y detección de palabras de riesgo.</summary>
public class BloqueosTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000006");
    private static readonly Guid OtroId = Guid.Parse("a0000000-0000-0000-0000-000000000008");
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly Mock<IBloqueoRepository> _repository = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private Bloqueo? _agregado;

    public BloqueosTests()
    {
        _currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(UsuarioId);
        _repository.Setup(r => r.UsuarioExisteAsync(OtroId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(r => r.Agregar(It.IsAny<Bloqueo>())).Callback<Bloqueo>(b => _agregado = b);
    }

    private BloquearUsuario Bloquear() => new(
        _repository.Object, new BloquearUsuarioRequestValidator(), _currentUser.Object, _unitOfWork.Object,
        new FakeTimeProvider(Ahora));

    private DesbloquearUsuario Desbloquear() => new(_repository.Object, _currentUser.Object, _unitOfWork.Object);

    [Fact]
    public async Task Bloquear_UsuarioExistente_GuardaElBloqueo()
    {
        await Bloquear().EjecutarAsync(new BloquearUsuarioRequest(OtroId));

        _agregado!.UsuarioId.Should().Be(UsuarioId);
        _agregado.BloqueadoId.Should().Be(OtroId);
        _agregado.CreadoEn.Should().Be(Ahora);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Bloquear_YaBloqueado_NoFallaNiDuplica()
    {
        _repository.Setup(r => r.ObtenerAsync(UsuarioId, OtroId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Bloqueo.Crear(UsuarioId, OtroId, Ahora.AddDays(-1)));

        await Bloquear().EjecutarAsync(new BloquearUsuarioRequest(OtroId));

        _repository.Verify(r => r.Agregar(It.IsAny<Bloqueo>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Bloquear_ASiMismo_LanzaDomainException()
    {
        var accion = () => Bloquear().EjecutarAsync(new BloquearUsuarioRequest(UsuarioId));

        await accion.Should().ThrowAsync<DomainException>().WithMessage("*ti mismo*");
    }

    [Fact]
    public async Task Bloquear_UsuarioInexistente_LanzaNotFound()
    {
        var accion = () => Bloquear().EjecutarAsync(new BloquearUsuarioRequest(Guid.NewGuid()));

        await accion.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Bloquear_SinUsuario_LanzaValidationException()
    {
        var accion = () => Bloquear().EjecutarAsync(new BloquearUsuarioRequest(Guid.Empty));

        await accion.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Desbloquear_Bloqueado_EliminaElBloqueo()
    {
        var bloqueo = Bloqueo.Crear(UsuarioId, OtroId, Ahora);
        _repository.Setup(r => r.ObtenerAsync(UsuarioId, OtroId, It.IsAny<CancellationToken>())).ReturnsAsync(bloqueo);

        await Desbloquear().EjecutarAsync(OtroId);

        _repository.Verify(r => r.Eliminar(bloqueo), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Desbloquear_NoBloqueado_NoFalla()
    {
        await Desbloquear().EjecutarAsync(OtroId);

        _repository.Verify(r => r.Eliminar(It.IsAny<Bloqueo>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Verificador_ConBloqueo_LanzaUsuarioBloqueado()
    {
        _repository.Setup(r => r.ExisteEntreAsync(OtroId, UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var accion = () => new VerificadorBloqueo(_repository.Object).ValidarSinBloqueoAsync(OtroId, UsuarioId);

        (await accion.Should().ThrowAsync<ReglaNegocioException>()).Which.Codigo.Should().Be(BloqueoUsuarios.CodigoError);
    }

    // ---- Detector de riesgo ----

    [Theory]
    [InlineData("Escríbeme al WHATSAPP", true)]
    [InlineData("pago por Tigo  Money", true)]
    [InlineData("Hago un depósito directo", true)]
    [InlineData("lo vemos fuera de la app", true)]
    [InlineData("¿Aceptas 2000 lempiras?", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void DetectorRiesgo_Texto_DetectaLasPalabrasDelCatalogo(string? texto, bool esperado)
    {
        var palabras = new[] { "whatsapp", "tigo money", "paypal", "fuera de la app", "deposito directo" }
            .Select(DetectorRiesgo.Normalizar);

        DetectorRiesgo.ContieneRiesgo(texto, palabras).Should().Be(esperado);
    }

    [Fact]
    public void DetectorRiesgo_Normalizar_QuitaAcentosMayusculasYEspacios()
    {
        DetectorRiesgo.Normalizar("  Depósito   DIRECTO ").Should().Be("deposito directo");
    }
}
