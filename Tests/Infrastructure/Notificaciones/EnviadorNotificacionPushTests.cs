using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using FluentAssertions;
using Infrastructure.Notifications;
using Moq;

namespace CardZone.Tests.Infrastructure.Notificaciones;

/// <summary>HU-14.2: canal Push con los tokens del usuario, el enlace en los datos y limpieza de tokens inválidos.</summary>
public class EnviadorNotificacionPushTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    private const string Enlace = "/pedidos/c0000000-0000-0000-0000-000000000001";
    private static readonly DestinatarioNotificacion Destinatario = new("comprador", "comprador@cardzone.hn");

    private readonly Mock<IDispositivoRepository> _dispositivos = new();
    private readonly Mock<IServicioPush> _push = new();
    private MensajePush? _enviado;
    private IReadOnlyCollection<string>? _tokensEnviados;

    public EnviadorNotificacionPushTests()
    {
        _dispositivos.Setup(d => d.ListarTokensAsync(UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync(["tok-1", "tok-2"]);
        DevolverDelPush(new ResultadoPush(2, []));
    }

    private void DevolverDelPush(ResultadoPush resultado) =>
        _push.Setup(p => p.EnviarAsync(It.IsAny<MensajePush>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .Callback<MensajePush, IReadOnlyCollection<string>, CancellationToken>((m, t, _) => { _enviado = m; _tokensEnviados = t; })
            .ReturnsAsync(resultado);

    private EnviadorNotificacionPush Enviador() => new(_dispositivos.Object, _push.Object);

    private static Notificacion NuevaNotificacion(string? enlace = Enlace) =>
        Notificacion.Crear(UsuarioId, TiposNotificacion.PagoSinRespuesta,
            "Pago sin respuesta", "El vendedor no respondió", enlace, DateTimeOffset.UtcNow);

    [Fact]
    public void Canal_EsPush()
    {
        Enviador().Canal.Should().Be(CanalesNotificacion.Push);
    }

    [Fact]
    public async Task Enviar_ConDispositivos_EnviaTituloTextoYDatosConEnlaceTipoEId()
    {
        var notificacion = NuevaNotificacion();

        await Enviador().EnviarAsync(notificacion, Destinatario);

        _enviado!.Titulo.Should().Be("Pago sin respuesta");
        _enviado.Texto.Should().Be("El vendedor no respondió");
        _enviado.Datos[EnviadorNotificacionPush.ClaveEnlace].Should().Be(Enlace);
        _enviado.Datos[EnviadorNotificacionPush.ClaveTipo].Should().Be(TiposNotificacion.PagoSinRespuesta);
        _enviado.Datos[EnviadorNotificacionPush.ClaveNotificacionId].Should().Be(notificacion.Id.ToString());
        _tokensEnviados.Should().Equal("tok-1", "tok-2");
    }

    [Fact]
    public async Task Enviar_SinEnlace_NoIncluyeLaClaveEnlace()
    {
        await Enviador().EnviarAsync(NuevaNotificacion(enlace: null), Destinatario);

        _enviado!.Datos.Should().NotContainKey(EnviadorNotificacionPush.ClaveEnlace);
    }

    [Fact]
    public async Task Enviar_UsuarioSinDispositivos_NoLlamaAFirebase()
    {
        _dispositivos.Setup(d => d.ListarTokensAsync(UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await Enviador().EnviarAsync(NuevaNotificacion(), Destinatario);

        _push.Verify(p => p.EnviarAsync(It.IsAny<MensajePush>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Enviar_FirebaseDevuelveTokensInvalidos_LosBorra()
    {
        DevolverDelPush(new ResultadoPush(1, ["tok-2"]));

        await Enviador().EnviarAsync(NuevaNotificacion(), Destinatario);

        _dispositivos.Verify(d => d.EliminarTokensAsync(
            It.Is<IReadOnlyCollection<string>>(t => t.Count == 1 && t.Contains("tok-2")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Enviar_TodosLosTokensValidos_NoBorraNada()
    {
        await Enviador().EnviarAsync(NuevaNotificacion(), Destinatario);

        _dispositivos.Verify(d => d.EliminarTokensAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
