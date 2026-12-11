using Application.Common.Interfaces;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using Application.Features.Administracion.Services;
using Application.Features.Administracion.Validators;
using Core.Entities;
using Core.Exceptions;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Administracion;

/// <summary>HU-15.5 CA2 (validaciones), CA4 (limpieza de caché al guardar) y CA5 (auditoría HU-15.1).</summary>
public class ActualizarPrecioTests
{
    private const string Clave = "destacado.7d";
    private static readonly DateTimeOffset Ahora = new(2026, 12, 11, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid AdminId = Guid.Parse("a0000000-0000-0000-0000-000000000001");

    private readonly Mock<IConfiguracionPrecioRepository> _repositoryMock = new();
    private readonly Mock<IRegistroAuditoriaAdmin> _auditoriaMock = new();
    private readonly Mock<IInvalidadorCachePrecios> _invalidadorMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly ActualizarPrecio _useCase;

    private readonly List<string> _secuencia = [];
    private ConfiguracionPrecio? _agregado;

    public ActualizarPrecioTests()
    {
        var tiempo = new FakeTimeProvider(Ahora);
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(AdminId);
        _repositoryMock.Setup(r => r.ExisteClaveAsync(Clave, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repositoryMock
            .Setup(r => r.ObtenerVigenteAsync(Clave, Ahora, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrecioVigente(Clave, 1.00m, "HNL", Ahora.AddMonths(-11), null));
        _repositoryMock
            .Setup(r => r.Agregar(It.IsAny<ConfiguracionPrecio>()))
            .Callback<ConfiguracionPrecio>(p => { _agregado = p; _secuencia.Add("agregar"); });
        _auditoriaMock
            .Setup(a => a.Registrar(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<object?>()))
            .Callback(() => _secuencia.Add("auditar"));
        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => _secuencia.Add("guardar"))
            .ReturnsAsync(2);
        _invalidadorMock.Setup(i => i.Invalidar(It.IsAny<string>())).Callback(() => _secuencia.Add("invalidar"));

        _useCase = new ActualizarPrecio(
            _repositoryMock.Object,
            _auditoriaMock.Object,
            _invalidadorMock.Object,
            _unitOfWorkMock.Object,
            _currentUserMock.Object,
            new ActualizarPrecioRequestValidator(tiempo),
            tiempo);
    }

    // ---------- CA2: crea el nuevo valor ----------

    [Fact]
    public async Task EjecutarAsync_SinFecha_CreaElPrecioVigenteDesdeAhoraConElAdmin()
    {
        var resultado = await _useCase.EjecutarAsync(Clave, new ActualizarPrecioRequest(75.50m, null));

        _agregado.Should().NotBeNull();
        _agregado!.Clave.Should().Be(Clave);
        _agregado.Monto.Should().Be(75.50m);
        _agregado.Moneda.Should().Be("HNL");
        _agregado.VigenteDesde.Should().Be(Ahora);
        _agregado.CreadoPor.Should().Be(AdminId);
        resultado.Programado.Should().BeFalse();
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaFutura_QuedaProgramado()
    {
        var resultado = await _useCase.EjecutarAsync(Clave, new ActualizarPrecioRequest(90m, Ahora.AddDays(7)));

        _agregado!.VigenteDesde.Should().Be(Ahora.AddDays(7));
        resultado.Programado.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task EjecutarAsync_MontoNoPositivo_LanzaValidationSinGuardar(decimal monto)
    {
        var accion = () => _useCase.EjecutarAsync(Clave, new ActualizarPrecioRequest(monto, null));

        (await accion.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().Contain(e => e.PropertyName == "Monto");
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_MontoConTresDecimales_LanzaValidation()
    {
        var accion = () => _useCase.EjecutarAsync(Clave, new ActualizarPrecioRequest(10.555m, null));

        await accion.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task EjecutarAsync_FechaEnElPasado_LanzaValidation()
    {
        var accion = () => _useCase.EjecutarAsync(Clave, new ActualizarPrecioRequest(50m, Ahora.AddHours(-1)));

        (await accion.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().Contain(e => e.PropertyName == "VigenteDesde");
    }

    [Fact]
    public async Task EjecutarAsync_ClaveInexistente_LanzaNotFoundSinGuardar()
    {
        var accion = () => _useCase.EjecutarAsync("destacado.99d", new ActualizarPrecioRequest(50m, null));

        await accion.Should().ThrowAsync<NotFoundException>();
        _repositoryMock.Verify(r => r.Agregar(It.IsAny<ConfiguracionPrecio>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_MismaClaveYFecha_LanzaConflict()
    {
        _repositoryMock
            .Setup(r => r.ExisteVigenciaAsync(Clave, Ahora.AddDays(1), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var accion = () => _useCase.EjecutarAsync(Clave, new ActualizarPrecioRequest(50m, Ahora.AddDays(1)));

        await accion.Should().ThrowAsync<ConflictException>();
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- CA4: limpia la caché al guardar ----------

    [Fact]
    public async Task EjecutarAsync_AlGuardar_LimpiaLaCacheDeLaClaveDespuesDeGuardar()
    {
        await _useCase.EjecutarAsync(Clave, new ActualizarPrecioRequest(75m, null));

        _invalidadorMock.Verify(i => i.Invalidar(Clave), Times.Once);
        _secuencia.Should().Equal("agregar", "auditar", "guardar", "invalidar");
    }

    [Fact]
    public async Task EjecutarAsync_SiFallaElGuardado_NoLimpiaLaCache()
    {
        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("BD caída"));

        var accion = () => _useCase.EjecutarAsync(Clave, new ActualizarPrecioRequest(75m, null));

        await accion.Should().ThrowAsync<InvalidOperationException>();
        _invalidadorMock.Verify(i => i.Invalidar(It.IsAny<string>()), Times.Never);
    }

    // ---------- CA5: auditoría ----------

    [Fact]
    public async Task EjecutarAsync_AlGuardar_AuditaAntesYDespuesEnElMismoGuardado()
    {
        object? antes = null, despues = null;
        _auditoriaMock
            .Setup(a => a.Registrar(ActualizarPrecio.AccionAuditoria, "configuracion_precio", Clave, It.IsAny<object?>(), It.IsAny<object?>()))
            .Callback<string, string, string, object?, object?>((_, _, _, a, d) => { antes = a; despues = d; _secuencia.Add("auditar"); });

        await _useCase.EjecutarAsync(Clave, new ActualizarPrecioRequest(75m, null));

        antes.Should().BeEquivalentTo(new { Monto = 1.00m, Moneda = "HNL", VigenteDesde = Ahora.AddMonths(-11) });
        despues.Should().BeEquivalentTo(new { Monto = 75m, Moneda = "HNL", VigenteDesde = Ahora });
        _secuencia.IndexOf("auditar").Should().BeLessThan(_secuencia.IndexOf("guardar"));
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
