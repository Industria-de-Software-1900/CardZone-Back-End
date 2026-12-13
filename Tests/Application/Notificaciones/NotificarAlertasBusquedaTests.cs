using Application.Features.Alertas.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Notificaciones.Manejadores;
using Core.Constants;
using Core.Events;
using FluentAssertions;
using Moq;

namespace CardZone.Tests.Application.Notificaciones;

/// <summary>HU-03.4: una publicación activada avisa a cada usuario con alertas que coinciden.</summary>
public class NotificarAlertasBusquedaTests
{
    private static readonly Guid PublicacionId = Guid.Parse("b0000000-0000-0000-0000-000000000001");
    private static readonly Guid VendedorId = Guid.Parse("a0000000-0000-0000-0000-000000000004");

    private readonly Mock<IAlertasCoincidentesReadRepository> _coincidencias = new();
    private readonly Mock<INotificacionService> _notificaciones = new();
    private readonly List<SolicitudNotificacion> _enviadas = [];

    public NotificarAlertasBusquedaTests()
    {
        _notificaciones.Setup(n => n.NotificarAsync(It.IsAny<SolicitudNotificacion>(), It.IsAny<CancellationToken>()))
            .Callback<SolicitudNotificacion, CancellationToken>((s, _) => _enviadas.Add(s))
            .Returns(Task.CompletedTask);
    }

    private Task Manejar(string titulo = "Charizard Holo Base Set") =>
        new NotificarAlertasBusqueda(_coincidencias.Object, _notificaciones.Object)
            .ManejarAsync(new PublicacionActivada(PublicacionId, VendedorId, titulo, DateTimeOffset.UtcNow));

    [Fact]
    public async Task Manejar_DosUsuariosCoinciden_NotificaACadaUnoConElEnlaceDeLaPublicacion()
    {
        var u1 = Guid.NewGuid();
        var u2 = Guid.NewGuid();
        _coincidencias.Setup(c => c.ListarUsuariosAsync(PublicacionId, It.IsAny<CancellationToken>())).ReturnsAsync([u1, u2]);

        await Manejar();

        _enviadas.Select(s => s.UsuarioId).Should().Equal(u1, u2);
        _enviadas.Should().OnlyContain(s =>
            s.Tipo == TiposNotificacion.AlertaBusqueda
            && s.Enlace == "/publicaciones/" + PublicacionId
            && s.Texto.Contains("Charizard Holo Base Set"));
    }

    [Fact]
    public async Task Manejar_NadieCoincide_NoNotifica()
    {
        _coincidencias.Setup(c => c.ListarUsuariosAsync(PublicacionId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await Manejar();

        _enviadas.Should().BeEmpty();
    }

    [Fact]
    public async Task Manejar_TituloMuyLargo_LoRecortaParaNoPasarElLargoDelTexto()
    {
        _coincidencias.Setup(c => c.ListarUsuariosAsync(PublicacionId, It.IsAny<CancellationToken>())).ReturnsAsync([Guid.NewGuid()]);

        await Manejar(new string('a', 400));

        _enviadas.Single().Texto.Length.Should().BeLessThanOrEqualTo(300);
    }
}
