using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Notificaciones.Services;
using Core.Constants;
using Core.Entities;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Notificaciones;

/// <summary>
/// HU-14.1: la notificación se guarda siempre y se envía por los canales activos; EP-14: pagos y
/// seguridad van por todos los canales aunque el usuario los haya desactivado.
/// </summary>
public class NotificacionServiceTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000301");
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
    private static readonly DestinatarioNotificacion Destinatario = new("PokeMaster99", "poke@cardzone.test");

    private readonly Mock<INotificacionWriteRepository> _writeRepoMock = new();
    private readonly Mock<INotificacionReadRepository> _readRepoMock = new();
    private readonly Mock<IPreferenciaNotificacionReadRepository> _preferenciasMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly EnviadorFalso _app = new(CanalesNotificacion.App);
    private readonly EnviadorFalso _correo = new(CanalesNotificacion.Correo);
    private readonly EnviadorFalso _push = new(CanalesNotificacion.Push);
    private readonly List<Notificacion> _guardadas = [];
    private readonly List<string> _orden = [];
    private readonly NotificacionService _service;

    public NotificacionServiceTests()
    {
        _writeRepoMock.Setup(r => r.Agregar(It.IsAny<Notificacion>())).Callback<Notificacion>(_guardadas.Add);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => _orden.Add("guardar"))
            .ReturnsAsync(1);
        _readRepoMock.Setup(r => r.ObtenerDestinatarioAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Destinatario);
        ConDesactivados(TiposNotificacion.AlertaBusqueda);
        foreach (var enviador in new[] { _app, _correo, _push })
            enviador.AlEnviar = () => _orden.Add(enviador.Canal);

        _service = new NotificacionService(
            _writeRepoMock.Object, _readRepoMock.Object, _preferenciasMock.Object, [_app, _correo, _push],
            _unitOfWorkMock.Object, new FakeTimeProvider(Ahora), NullLogger<NotificacionService>.Instance);
    }

    private void ConDesactivados(string tipo, params string[] canales) =>
        _preferenciasMock.Setup(p => p.ListarCanalesDesactivadosAsync(UsuarioId, tipo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(canales);

    private static SolicitudNotificacion Solicitud(string tipo) =>
        new(UsuarioId, tipo, "Apareció lo que buscas", "Se publicó Charizard.", "/publicaciones/b01");

    [Fact]
    public async Task Notificar_SinPreferencias_GuardaYEnviaPorTodosLosCanales()
    {
        // Act
        await _service.NotificarAsync(Solicitud(TiposNotificacion.AlertaBusqueda));

        // Assert
        var notificacion = _guardadas.Should().ContainSingle().Subject;
        notificacion.UsuarioId.Should().Be(UsuarioId);
        notificacion.Tipo.Should().Be(TiposNotificacion.AlertaBusqueda);
        notificacion.Titulo.Should().Be("Apareció lo que buscas");
        notificacion.Enlace.Should().Be("/publicaciones/b01");
        notificacion.CreadaEn.Should().Be(Ahora);
        notificacion.LeidaEn.Should().BeNull();

        // Se guarda antes de enviar: el aviso en vivo apunta a una notificación que ya existe.
        _orden.Should().Equal("guardar", CanalesNotificacion.App, CanalesNotificacion.Correo, CanalesNotificacion.Push);
        _correo.Enviadas.Should().ContainSingle().Which.Should().Be((notificacion, Destinatario));
    }

    [Fact]
    public async Task Notificar_CanalesDesactivados_SoloEnviaPorLosActivos()
    {
        // Arrange
        ConDesactivados(TiposNotificacion.AlertaBusqueda, CanalesNotificacion.Correo, CanalesNotificacion.Push);

        // Act
        await _service.NotificarAsync(Solicitud(TiposNotificacion.AlertaBusqueda));

        // Assert
        _guardadas.Should().ContainSingle(); // la notificación se guarda igual
        _app.Enviadas.Should().ContainSingle();
        _correo.Enviadas.Should().BeEmpty();
        _push.Enviadas.Should().BeEmpty();
    }

    [Fact]
    public async Task Notificar_TodosLosCanalesDesactivados_GuardaSinEnviarNiBuscarDestinatario()
    {
        // Arrange
        ConDesactivados(TiposNotificacion.AlertaBusqueda,
            CanalesNotificacion.App, CanalesNotificacion.Correo, CanalesNotificacion.Push);

        // Act
        await _service.NotificarAsync(Solicitud(TiposNotificacion.AlertaBusqueda));

        // Assert
        _guardadas.Should().ContainSingle();
        _orden.Should().Equal("guardar");
        _readRepoMock.Verify(r => r.ObtenerDestinatarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(TiposNotificacion.PagoConfirmado)]
    [InlineData(TiposNotificacion.ContrasenaRestablecida)]
    public async Task Notificar_AvisoObligatorio_IgnoraPreferenciasYEnviaPorTodos(string tipo)
    {
        // Arrange: aunque existieran filas desactivadas, no se consultan.
        ConDesactivados(tipo, CanalesNotificacion.Correo, CanalesNotificacion.Push);

        // Act
        await _service.NotificarAsync(Solicitud(tipo));

        // Assert
        _app.Enviadas.Should().ContainSingle();
        _correo.Enviadas.Should().ContainSingle();
        _push.Enviadas.Should().ContainSingle();
        _preferenciasMock.Verify(p => p.ListarCanalesDesactivadosAsync(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Notificar_UnCanalFalla_LosDemasSeEnvianIgual()
    {
        // Arrange
        _correo.Fallar = true;

        // Act
        var act = () => _service.NotificarAsync(Solicitud(TiposNotificacion.PagoConfirmado));

        // Assert
        await act.Should().NotThrowAsync();
        _app.Enviadas.Should().ContainSingle();
        _push.Enviadas.Should().ContainSingle();
        _guardadas.Should().ContainSingle();
    }

    [Fact]
    public async Task Notificar_UsuarioInexistente_SoloGuarda()
    {
        // Arrange
        _readRepoMock.Setup(r => r.ObtenerDestinatarioAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((DestinatarioNotificacion?)null);

        // Act
        await _service.NotificarAsync(Solicitud(TiposNotificacion.PagoConfirmado));

        // Assert
        _guardadas.Should().ContainSingle();
        _orden.Should().Equal("guardar");
    }

    [Fact]
    public async Task Notificar_FallaAlGuardar_NoEnviaNada()
    {
        // Arrange
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("BD caída"));

        // Act
        var act = () => _service.NotificarAsync(Solicitud(TiposNotificacion.PagoConfirmado));

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _app.Enviadas.Should().BeEmpty();
    }

    private sealed class EnviadorFalso(string canal) : IEnviadorNotificacion
    {
        public string Canal { get; } = canal;
        public bool Fallar { get; set; }
        public Action? AlEnviar { get; set; }
        public List<(Notificacion, DestinatarioNotificacion)> Enviadas { get; } = [];

        public Task EnviarAsync(Notificacion notificacion, DestinatarioNotificacion destinatario,
            CancellationToken cancellationToken = default)
        {
            AlEnviar?.Invoke();
            if (Fallar)
                throw new IOException($"Fallo simulado en {Canal}.");

            Enviadas.Add((notificacion, destinatario));
            return Task.CompletedTask;
        }
    }
}
