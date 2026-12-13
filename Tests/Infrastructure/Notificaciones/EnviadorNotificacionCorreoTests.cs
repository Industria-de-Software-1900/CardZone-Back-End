using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Features.Notificaciones.DTOs;
using Core.Constants;
using Core.Entities;
using FluentAssertions;
using Infrastructure.Notifications;
using Microsoft.Extensions.Options;
using Moq;

namespace CardZone.Tests.Infrastructure.Notificaciones;

/// <summary>HU-14.1: canal Correo con IServicioCorreo, enlace absoluto al front y HTML escapado.</summary>
public class EnviadorNotificacionCorreoTests
{
    private readonly Mock<IServicioCorreo> _correoMock = new();
    private readonly EnviadorNotificacionCorreo _enviador;

    public EnviadorNotificacionCorreoTests()
    {
        _enviador = new EnviadorNotificacionCorreo(_correoMock.Object,
            Options.Create(new RecuperacionContrasenaOptions { FrontendBaseUrl = "https://app.cardzone.hn/" }));
    }

    private static Notificacion NuevaNotificacion(string? enlace = "/pedidos/c01") =>
        Notificacion.Crear(Guid.NewGuid(), TiposNotificacion.PagoRechazado,
            "Comprobante rechazado", "Motivo: <script>alert(1)</script>", enlace, DateTimeOffset.UtcNow);

    [Fact]
    public async Task Enviar_ConCorreo_EnviaConAsuntoYEnlaceAbsolutoEscapandoHtml()
    {
        // Arrange
        string? cuerpo = null;
        _correoMock.Setup(c => c.EnviarCorreoAsync("poke@cardzone.test", "Comprobante rechazado · CardZone",
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, string, CancellationToken>((_, _, html, _) => cuerpo = html)
            .Returns(Task.CompletedTask);

        // Act
        await _enviador.EnviarAsync(NuevaNotificacion(), new DestinatarioNotificacion("Poke<Master>", "poke@cardzone.test"));

        // Assert
        cuerpo.Should().Contain("https://app.cardzone.hn/pedidos/c01");
        cuerpo.Should().Contain("Poke&lt;Master&gt;").And.Contain("&lt;script&gt;").And.NotContain("<script>");
    }

    [Fact]
    public void CrearCuerpo_SinEnlace_NoIncluyeBoton()
    {
        // Act
        var cuerpo = _enviador.CrearCuerpo(NuevaNotificacion(enlace: null), new DestinatarioNotificacion("Poke", "p@cz.hn"));

        // Assert
        cuerpo.Should().NotContain("Ver en CardZone");
    }

    [Fact]
    public async Task Enviar_SinCorreo_NoEnvia()
    {
        // Act
        await _enviador.EnviarAsync(NuevaNotificacion(), new DestinatarioNotificacion("Poke", null));

        // Assert
        _correoMock.VerifyNoOtherCalls();
    }
}
