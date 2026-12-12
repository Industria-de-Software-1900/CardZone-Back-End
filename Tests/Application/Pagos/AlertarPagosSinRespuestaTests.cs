using Application.Common.Interfaces;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Interfaces;
using Application.Features.Pagos.Services;
using Core.Constants;
using Core.Entities;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using static CardZone.Tests.Application.Pagos.PagosDePrueba;

namespace CardZone.Tests.Application.Pagos;

/// <summary>HU-10.1: vencimiento del plazo de 48 h → una alerta por moderador y comprobante.</summary>
public class AlertarPagosSinRespuestaTests
{
    private static readonly Guid AdminId = Guid.Parse("a0000000-0000-0000-0000-000000000201");
    private static readonly Guid SuperAdminId = Guid.Parse("a0000000-0000-0000-0000-000000000202");
    private static readonly Guid OtroPedidoId = Guid.Parse("c0000000-0000-0000-0000-000000000102");

    private readonly Mock<IPagosSinRespuestaReadRepository> _readRepoMock = new();
    private readonly Mock<INotificacionWriteRepository> _notificacionesMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly List<Notificacion> _creadas = [];
    private readonly AlertarPagosSinRespuesta _useCase;

    public AlertarPagosSinRespuestaTests()
    {
        _notificacionesMock.Setup(n => n.Agregar(It.IsAny<Notificacion>())).Callback<Notificacion>(_creadas.Add);
        _readRepoMock.Setup(r => r.ListarModeradoresAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([AdminId, SuperAdminId]);

        _useCase = new AlertarPagosSinRespuesta(
            _readRepoMock.Object, _notificacionesMock.Object, _unitOfWorkMock.Object, new FakeTimeProvider(Ahora));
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
        _creadas.Should().HaveCount(4);
        _creadas.Should().OnlyContain(n => n.Tipo == TiposNotificacion.PagoSinRespuesta
                                           && n.Titulo == AlertarPagosSinRespuesta.Titulo
                                           && n.CreadaEn == Ahora);
        _creadas.Select(n => n.UsuarioId).Should().BeEquivalentTo([AdminId, SuperAdminId, AdminId, SuperAdminId]);
        _creadas.Where(n => n.Enlace == $"/pedidos/{PedidoId}").Should().HaveCount(2)
            .And.OnlyContain(n => n.Texto.Contains(PedidoId.ToString()) && n.Texto.Contains("48 horas"));
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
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
    public async Task Ejecutar_SinVencidos_NoNotificaNiGuarda()
    {
        // Arrange
        ConVencidos();

        // Act
        var alertados = await _useCase.EjecutarAsync();

        // Assert
        alertados.Should().Be(0);
        _notificacionesMock.VerifyNoOtherCalls();
        _readRepoMock.Verify(r => r.ListarModeradoresAsync(It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Ejecutar_SinModeradores_NoGuardaParaReintentarDespues()
    {
        // Arrange
        ConVencidos(new PagoSinRespuesta(Guid.NewGuid(), PedidoId, Ahora.AddHours(-50)));
        _readRepoMock.Setup(r => r.ListarModeradoresAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

        // Act
        var alertados = await _useCase.EjecutarAsync();

        // Assert
        alertados.Should().Be(0);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
