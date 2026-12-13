using Application.Common.Interfaces;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Notificaciones.Services;
using Core.Constants;
using Core.Entities;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Notificaciones;

/// <summary>HU-14.2: NotificacionService envía push cuando el canal está activo, con el enlace en los datos.</summary>
public class NotificacionServiceTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);
    private const string Tipo = TiposNotificacion.PagoSinRespuesta;
    private const string Enlace = "/pedidos/c0000000-0000-0000-0000-000000000001";

    private readonly Mock<IPreferenciaNotificacionRepository> _preferencias = new();
    private readonly Mock<INotificacionWriteRepository> _notificaciones = new();
    private readonly Mock<IDispositivoRepository> _dispositivos = new();
    private readonly Mock<IServicioPush> _push = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly List<string> _orden = [];
    private readonly List<Notificacion> _guardadas = [];

    public NotificacionServiceTests()
    {
        // Sin preferencias guardadas, todos los canales están activos.
        _preferencias.Setup(p => p.EstaActivoAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _notificaciones.Setup(n => n.Agregar(It.IsAny<Notificacion>())).Callback<Notificacion>(_guardadas.Add);
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => _orden.Add("guardar")).ReturnsAsync(1);
        _dispositivos.Setup(d => d.ListarTokensAsync(UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync(["tok-1", "tok-2"]);
        _push.Setup(p => p.EnviarAsync(It.IsAny<MensajePush>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .Callback(() => _orden.Add("push"))
            .ReturnsAsync(new ResultadoPush(2, []));
    }

    private NotificacionService Servicio() => new(
        _preferencias.Object, _notificaciones.Object, _dispositivos.Object, _push.Object,
        _unitOfWork.Object, new FakeTimeProvider(Ahora));

    private void Canal(string canal, bool activo) =>
        _preferencias.Setup(p => p.EstaActivoAsync(UsuarioId, Tipo, canal, It.IsAny<CancellationToken>())).ReturnsAsync(activo);

    [Fact]
    public async Task Notificar_CanalPushActivo_EnviaPushConElEnlaceInternoEnLosDatos()
    {
        MensajePush? enviado = null;
        IReadOnlyCollection<string>? destinatarios = null;
        _push.Setup(p => p.EnviarAsync(It.IsAny<MensajePush>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .Callback<MensajePush, IReadOnlyCollection<string>, CancellationToken>((m, t, _) => { enviado = m; destinatarios = t; })
            .ReturnsAsync(new ResultadoPush(2, []));

        await Servicio().NotificarAsync(UsuarioId, Tipo, "Pago sin respuesta", "El vendedor no respondió", Enlace);

        enviado.Should().NotBeNull();
        enviado!.Titulo.Should().Be("Pago sin respuesta");
        enviado.Texto.Should().Be("El vendedor no respondió");
        enviado.Datos[NotificacionService.ClaveEnlace].Should().Be(Enlace);
        enviado.Datos[NotificacionService.ClaveTipo].Should().Be(Tipo);
        enviado.Datos[NotificacionService.ClaveNotificacionId].Should().Be(_guardadas.Single().Id.ToString());
        destinatarios.Should().Equal("tok-1", "tok-2");
    }

    [Fact]
    public async Task Notificar_GuardaLaNotificacionEnLaAppAntesDelPush()
    {
        await Servicio().NotificarAsync(UsuarioId, Tipo, "Título", "Texto", Enlace);

        var guardada = _guardadas.Should().ContainSingle().Subject;
        guardada.UsuarioId.Should().Be(UsuarioId);
        guardada.Tipo.Should().Be(Tipo);
        guardada.Enlace.Should().Be(Enlace);
        guardada.CreadaEn.Should().Be(Ahora);
        _orden.Should().Equal("guardar", "push");
    }

    [Fact]
    public async Task Notificar_CanalPushInactivo_NoEnviaPushPeroGuardaLaNotificacion()
    {
        Canal(CanalesNotificacion.Push, false);

        await Servicio().NotificarAsync(UsuarioId, Tipo, "Título", "Texto", Enlace);

        _guardadas.Should().ContainSingle();
        _dispositivos.Verify(d => d.ListarTokensAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _push.Verify(p => p.EnviarAsync(It.IsAny<MensajePush>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Notificar_CanalAppInactivo_NoGuardaPeroEnviaPushSinIdDeNotificacion()
    {
        Canal(CanalesNotificacion.App, false);
        MensajePush? enviado = null;
        _push.Setup(p => p.EnviarAsync(It.IsAny<MensajePush>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .Callback<MensajePush, IReadOnlyCollection<string>, CancellationToken>((m, _, _) => enviado = m)
            .ReturnsAsync(new ResultadoPush(2, []));

        await Servicio().NotificarAsync(UsuarioId, Tipo, "Título", "Texto", Enlace);

        _guardadas.Should().BeEmpty();
        enviado!.Datos.Should().ContainKey(NotificacionService.ClaveEnlace);
        enviado.Datos.Should().NotContainKey(NotificacionService.ClaveNotificacionId);
    }

    [Fact]
    public async Task Notificar_SinEnlace_NoIncluyeLaClaveEnlaceEnLosDatos()
    {
        MensajePush? enviado = null;
        _push.Setup(p => p.EnviarAsync(It.IsAny<MensajePush>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .Callback<MensajePush, IReadOnlyCollection<string>, CancellationToken>((m, _, _) => enviado = m)
            .ReturnsAsync(new ResultadoPush(2, []));

        await Servicio().NotificarAsync(UsuarioId, Tipo, "Título", "Texto", null);

        enviado!.Datos.Should().NotContainKey(NotificacionService.ClaveEnlace);
    }

    [Fact]
    public async Task Notificar_UsuarioSinDispositivos_NoLlamaAFirebase()
    {
        _dispositivos.Setup(d => d.ListarTokensAsync(UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await Servicio().NotificarAsync(UsuarioId, Tipo, "Título", "Texto", Enlace);

        _push.Verify(p => p.EnviarAsync(It.IsAny<MensajePush>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Notificar_FirebaseDevuelveTokensInvalidos_LosBorra()
    {
        _push.Setup(p => p.EnviarAsync(It.IsAny<MensajePush>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ResultadoPush(1, ["tok-2"]));

        await Servicio().NotificarAsync(UsuarioId, Tipo, "Título", "Texto", Enlace);

        _dispositivos.Verify(d => d.EliminarTokensAsync(
            It.Is<IReadOnlyCollection<string>>(t => t.Count == 1 && t.Contains("tok-2")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Notificar_TodosLosTokensValidos_NoBorraNada()
    {
        await Servicio().NotificarAsync(UsuarioId, Tipo, "Título", "Texto", Enlace);

        _dispositivos.Verify(d => d.EliminarTokensAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
