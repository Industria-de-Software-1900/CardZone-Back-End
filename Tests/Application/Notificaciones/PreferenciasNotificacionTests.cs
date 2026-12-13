using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Notificaciones.Services;
using Application.Features.Notificaciones.Validators;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace CardZone.Tests.Application.Notificaciones;

/// <summary>HU-14.1: GET y PUT de preferencias. EP-14: pagos y seguridad no se pueden desactivar.</summary>
public class PreferenciasNotificacionTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000321");

    private readonly Mock<IPreferenciaNotificacionReadRepository> _readRepoMock = new();
    private readonly Mock<IPreferenciaNotificacionWriteRepository> _writeRepoMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly List<PreferenciaNotificacion> _existentes = [];
    private readonly List<PreferenciaNotificacion> _agregadas = [];
    private readonly ObtenerPreferenciasNotificacion _obtener;
    private readonly ActualizarPreferenciasNotificacion _actualizar;

    public PreferenciasNotificacionTests()
    {
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(UsuarioId);
        _readRepoMock.Setup(r => r.ListarAsync(UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _writeRepoMock.Setup(r => r.ObtenerDelUsuarioAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_existentes);
        _writeRepoMock.Setup(r => r.Agregar(It.IsAny<PreferenciaNotificacion>()))
            .Callback<PreferenciaNotificacion>(_agregadas.Add);

        _obtener = new ObtenerPreferenciasNotificacion(_readRepoMock.Object, _currentUserMock.Object);
        _actualizar = new ActualizarPreferenciasNotificacion(
            new ActualizarPreferenciasRequestValidator(), _writeRepoMock.Object, _obtener,
            _currentUserMock.Object, _unitOfWorkMock.Object);
    }

    private void VerificarNoGuardo()
    {
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _agregadas.Should().BeEmpty();
    }

    // ---------- GET ----------

    [Fact]
    public async Task Obtener_SinFilas_TodoActivoYSinTiposInternos()
    {
        // Act
        var preferencias = await _obtener.EjecutarAsync();

        // Assert
        preferencias.Should().OnlyContain(p => p.App && p.Correo && p.Push);
        preferencias.Select(p => p.Tipo).Should().NotContain(TiposNotificacion.PagoSinRespuesta);
        preferencias.Should().HaveCount(CatalogoNotificaciones.Tipos.Count(t => t.EnPreferencias));
        preferencias.Single(p => p.Tipo == TiposNotificacion.PagoConfirmado).Obligatoria.Should().BeTrue();
        preferencias.Single(p => p.Tipo == TiposNotificacion.AlertaBusqueda).Obligatoria.Should().BeFalse();
    }

    [Fact]
    public async Task Obtener_ConFilasDesactivadas_LasRefleja()
    {
        // Arrange
        _readRepoMock.Setup(r => r.ListarAsync(UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new PreferenciaGuardada(TiposNotificacion.AlertaBusqueda, CanalesNotificacion.Correo, false),
            new PreferenciaGuardada(TiposNotificacion.AlertaBusqueda, CanalesNotificacion.Push, true),
            // Fila vieja de un obligatorio: se ignora, sigue activo.
            new PreferenciaGuardada(TiposNotificacion.PagoConfirmado, CanalesNotificacion.Correo, false)
        ]);

        // Act
        var preferencias = await _obtener.EjecutarAsync();

        // Assert
        preferencias.Single(p => p.Tipo == TiposNotificacion.AlertaBusqueda)
            .Should().BeEquivalentTo(new { App = true, Correo = false, Push = true });
        preferencias.Single(p => p.Tipo == TiposNotificacion.PagoConfirmado)
            .Should().BeEquivalentTo(new { App = true, Correo = true, Push = true });
    }

    // ---------- PUT ----------

    [Fact]
    public async Task Actualizar_DesactivarCanalesConfigurables_AgregaSoloLasFilasDesactivadas()
    {
        // Act
        var resultado = await _actualizar.EjecutarAsync(new ActualizarPreferenciasRequest(
            [new PreferenciaCanalesRequest(TiposNotificacion.MensajeNuevo, App: true, Correo: false, Push: false)]));

        // Assert
        _agregadas.Select(p => (p.UsuarioId, p.Tipo, p.Canal, p.Activa)).Should().BeEquivalentTo(new[]
        {
            (UsuarioId, TiposNotificacion.MensajeNuevo, CanalesNotificacion.Correo, false),
            (UsuarioId, TiposNotificacion.MensajeNuevo, CanalesNotificacion.Push, false)
        });
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        resultado.Should().NotBeEmpty(); // devuelve el estado actualizado (GET)
    }

    [Fact]
    public async Task Actualizar_ReactivarCanal_ActualizaLaFilaExistente()
    {
        // Arrange
        var existente = PreferenciaNotificacion.Crear(
            UsuarioId, TiposNotificacion.AlertaBusqueda, CanalesNotificacion.Correo, false);
        _existentes.Add(existente);

        // Act
        await _actualizar.EjecutarAsync(new ActualizarPreferenciasRequest(
            [new PreferenciaCanalesRequest(TiposNotificacion.AlertaBusqueda, true, true, true)]));

        // Assert
        existente.Activa.Should().BeTrue();
        _agregadas.Should().BeEmpty();
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Actualizar_DesactivarAvisoDePago_LanzaReglaNegocioSinGuardarNada()
    {
        // Act: el primer cambio es válido, pero el segundo es obligatorio → no se guarda ninguno.
        var act = () => _actualizar.EjecutarAsync(new ActualizarPreferenciasRequest(
        [
            new PreferenciaCanalesRequest(TiposNotificacion.MensajeNuevo, true, false, true),
            new PreferenciaCanalesRequest(TiposNotificacion.PagoRechazado, true, false, true)
        ]));

        // Assert
        (await act.Should().ThrowAsync<ReglaNegocioException>())
            .Which.Codigo.Should().Be(CatalogoNotificaciones.CodigoPreferenciaObligatoria);
        VerificarNoGuardo();
    }

    [Fact]
    public async Task Actualizar_AvisoDeSeguridadTodoActivo_SeAceptaSinGuardarFilas()
    {
        // Act
        await _actualizar.EjecutarAsync(new ActualizarPreferenciasRequest(
            [new PreferenciaCanalesRequest(TiposNotificacion.ContrasenaRestablecida, true, true, true)]));

        // Assert
        _agregadas.Should().BeEmpty();
    }

    public static TheoryData<ActualizarPreferenciasRequest> RequestsInvalidos => new()
    {
        new ActualizarPreferenciasRequest(null),
        new ActualizarPreferenciasRequest([]),
        new ActualizarPreferenciasRequest([new PreferenciaCanalesRequest("NoExiste", true, true, true)]),
        new ActualizarPreferenciasRequest(
            [new PreferenciaCanalesRequest(TiposNotificacion.PagoSinRespuesta, true, true, true)]),
        new ActualizarPreferenciasRequest(
        [
            new PreferenciaCanalesRequest(TiposNotificacion.MensajeNuevo, true, true, true),
            new PreferenciaCanalesRequest(TiposNotificacion.MensajeNuevo, false, true, true)
        ])
    };

    [Theory]
    [MemberData(nameof(RequestsInvalidos))]
    public async Task Actualizar_RequestInvalido_LanzaValidation(ActualizarPreferenciasRequest request)
    {
        // Act
        var act = () => _actualizar.EjecutarAsync(request);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        VerificarNoGuardo();
    }
}
