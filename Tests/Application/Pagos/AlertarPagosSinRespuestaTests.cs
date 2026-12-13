using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Interfaces;
using Application.Features.Pagos.Services;
using Core.Constants;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using static CardZone.Tests.Application.Pagos.PagosDePrueba;

namespace CardZone.Tests.Application.Pagos;

/// <summary>
/// HU-10.1: vencimiento del plazo de 48 h → una alerta por moderador y comprobante, enviada por
/// NotificacionService (HU-14.1) como aviso obligatorio de pagos.
/// </summary>
public class AlertarPagosSinRespuestaTests
{
    private static readonly Guid AdminId = Guid.Parse("a0000000-0000-0000-0000-000000000201");
    private static readonly Guid SuperAdminId = Guid.Parse("a0000000-0000-0000-0000-000000000202");
    private static readonly Guid OtroPedidoId = Guid.Parse("c0000000-0000-0000-0000-000000000102");

    private readonly Mock<IPagosSinRespuestaReadRepository> _readRepoMock = new();
    private readonly Mock<INotificacionService> _notificacionesMock = new();
    private readonly List<SolicitudNotificacion> _enviadas = [];
    private readonly AlertarPagosSinRespuesta _useCase;

    public AlertarPagosSinRespuestaTests()
    {
        _notificacionesMock
            .Setup(n => n.NotificarAsync(It.IsAny<SolicitudNotificacion>(), It.IsAny<CancellationToken>()))
            .Callback<SolicitudNotificacion, CancellationToken>((s, _) => _enviadas.Add(s))
            .Returns(Task.CompletedTask);
        _readRepoMock.Setup(r => r.ListarModeradoresAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([AdminId, SuperAdminId]);

        _useCase = new AlertarPagosSinRespuesta(
            _readRepoMock.Object, _notificacionesMock.Object, new FakeTimeProvider(Ahora));
    }

    private void ConVencidos(params PagoSinRespuesta[] vencidos) =>
        _readRepoMock.Setup(r => r.ListarAsync(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(vencidos);

    [Fact]
    public async Task Ejecutar_PlazoVencido_NotificaACadaModeradorPorComprobante()
    {
        // Arrange
        ConVencidos(
            new PagoSinRespuesta(Guid.NewGuid(), PedidoId, Ahora.AddHours(-49)),
            new PagoSinRespuesta(Guid.NewGuid(), OtroPedidoId, Ahora.AddDays(-5)));

        // Act
        var alertados = await _useCase.EjecutarAsync();

        // Assert
        alertados.Should().Be(2);
        _enviadas.Should().HaveCount(4);
        _enviadas.Should().OnlyContain(s => s.Tipo == TiposNotificacion.PagoSinRespuesta
                                            && s.Titulo == AlertarPagosSinRespuesta.Titulo);
        _enviadas.Select(s => s.UsuarioId).Should().BeEquivalentTo([AdminId, SuperAdminId, AdminId, SuperAdminId]);
        _enviadas.Where(s => s.Enlace == $"/pedidos/{PedidoId}").Should().HaveCount(2)
            .And.OnlyContain(s => s.Texto.Contains(PedidoId.ToString()) && s.Texto.Contains("48 horas"));
    }

    [Fact]
    public async Task Ejecutar_ConsultaComprobantesSubidosHaceAlMenos48Horas()
    {
        // Arrange
        ConVencidos();

        // Act
        await _useCase.EjecutarAsync();

        // Assert
        _readRepoMock.Verify(r => r.ListarAsync(Ahora.AddHours(-48), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Ejecutar_SinVencidos_NoNotifica()
    {
        // Arrange
        ConVencidos();

        // Act
        var alertados = await _useCase.EjecutarAsync();

        // Assert
        alertados.Should().Be(0);
        _notificacionesMock.VerifyNoOtherCalls();
        _readRepoMock.Verify(r => r.ListarModeradoresAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Ejecutar_SinModeradores_NoNotificaParaReintentarDespues()
    {
        // Arrange
        ConVencidos(new PagoSinRespuesta(Guid.NewGuid(), PedidoId, Ahora.AddHours(-50)));
        _readRepoMock.Setup(r => r.ListarModeradoresAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        // Act
        var alertados = await _useCase.EjecutarAsync();

        // Assert
        alertados.Should().Be(0);
        _notificacionesMock.VerifyNoOtherCalls();
    }
}
