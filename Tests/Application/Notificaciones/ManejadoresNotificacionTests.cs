using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Notificaciones.Manejadores;
using Core.Constants;
using Core.Events;
using FluentAssertions;
using Moq;

namespace CardZone.Tests.Application.Notificaciones;

/// <summary>HU-14.1: cada evento de dominio avisa a la persona correcta con el tipo y el enlace correctos.</summary>
public class ManejadoresNotificacionTests
{
    private static readonly Guid PedidoId = Guid.Parse("c0000000-0000-0000-0000-000000000401");
    private static readonly Guid CompradorId = Guid.Parse("a0000000-0000-0000-0000-000000000401");
    private static readonly Guid VendedorId = Guid.Parse("a0000000-0000-0000-0000-000000000402");
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly Mock<INotificacionService> _notificacionesMock = new();
    private SolicitudNotificacion? _enviada;

    public ManejadoresNotificacionTests()
    {
        _notificacionesMock
            .Setup(n => n.NotificarAsync(It.IsAny<SolicitudNotificacion>(), It.IsAny<CancellationToken>()))
            .Callback<SolicitudNotificacion, CancellationToken>((s, _) => _enviada = s)
            .Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task ComprobanteEnviado_AvisaAlVendedorConElPlazo()
    {
        // Act
        await new NotificarComprobantePagoEnviado(_notificacionesMock.Object)
            .ManejarAsync(new ComprobantePagoEnviado(PedidoId, CompradorId, VendedorId, Ahora));

        // Assert
        _enviada!.UsuarioId.Should().Be(VendedorId);
        _enviada.Tipo.Should().Be(TiposNotificacion.ComprobanteEnviado);
        _enviada.Texto.Should().Contain("48 horas");
        _enviada.Enlace.Should().Be($"/pedidos/{PedidoId}");
    }

    [Fact]
    public async Task PagoConfirmado_AvisaAlComprador()
    {
        // Act
        await new NotificarPagoConfirmado(_notificacionesMock.Object)
            .ManejarAsync(new PagoConfirmado(PedidoId, CompradorId, VendedorId, Ahora));

        // Assert
        _enviada!.UsuarioId.Should().Be(CompradorId);
        _enviada.Tipo.Should().Be(TiposNotificacion.PagoConfirmado);
        _enviada.Enlace.Should().Be($"/pedidos/{PedidoId}");
    }

    [Theory]
    [InlineData(" El monto no coincide ", "Motivo: El monto no coincide.")]
    [InlineData(null, "rechazó tu comprobante de pago. Puedes subir")]
    public async Task PagoRechazado_AvisaAlCompradorConElMotivo(string? motivo, string textoEsperado)
    {
        // Act
        await new NotificarPagoRechazado(_notificacionesMock.Object)
            .ManejarAsync(new PagoRechazado(PedidoId, CompradorId, VendedorId, motivo, Ahora));

        // Assert
        _enviada!.UsuarioId.Should().Be(CompradorId);
        _enviada.Tipo.Should().Be(TiposNotificacion.PagoRechazado);
        _enviada.Texto.Should().Contain(textoEsperado);
    }

    [Fact]
    public async Task ContrasenaRestablecida_AvisoDeSeguridadSinEnlace()
    {
        // Act
        await new NotificarContrasenaRestablecida(_notificacionesMock.Object)
            .ManejarAsync(new ContrasenaRestablecida(CompradorId, Ahora));

        // Assert
        _enviada!.UsuarioId.Should().Be(CompradorId);
        _enviada.Tipo.Should().Be(TiposNotificacion.ContrasenaRestablecida);
        _enviada.Enlace.Should().BeNull();
    }
}
