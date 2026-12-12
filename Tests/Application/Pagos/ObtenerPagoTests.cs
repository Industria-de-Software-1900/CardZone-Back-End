using Application.Common.Interfaces;
using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Interfaces;
using Application.Features.Pagos.Services;
using Core.Constants;
using Core.Exceptions;
using FluentAssertions;
using Moq;
using static CardZone.Tests.Application.Pagos.PagosDePrueba;

namespace CardZone.Tests.Application.Pagos;

/// <summary>HU-10.1: estado del pago visto por cada parte, plazo de 48 h y motivo del rechazo.</summary>
public class ObtenerPagoTests
{
    private const string UrlPdf = "https://media.cardzone.hn/comprobantes/c01/3f2a.pdf?v=1";
    private static readonly DateTimeOffset SubidoEn = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<IPagoReadRepository> _readRepoMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly ObtenerPago _useCase;

    public ObtenerPagoTests()
    {
        _useCase = new ObtenerPago(_readRepoMock.Object, _currentUserMock.Object);
    }

    private Task<PagoPedidoResponse> ObtenerComo(Guid usuarioId, DatosPagoPedido? datos)
    {
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);
        _readRepoMock.Setup(r => r.ObtenerAsync(PedidoId, It.IsAny<CancellationToken>())).ReturnsAsync(datos);
        return _useCase.EjecutarAsync(PedidoId);
    }

    private static DatosPagoPedido Datos(string? estado, string? url = UrlPdf, string? nota = null) =>
        new(PedidoId, CompradorId, VendedorId, 2500m, estado, estado is null ? null : url,
            estado is null ? null : SubidoEn, nota);

    [Fact]
    public async Task Obtener_SinPago_CompradorDebeSubirComprobante()
    {
        // Act
        var pago = await ObtenerComo(CompradorId, Datos(null));

        // Assert
        pago.Should().Be(new PagoPedidoResponse(
            PedidoId, RolesPedido.Comprador, 2500m, EstadosPagoPedido.PendienteComprobante, null, null, null));
    }

    [Fact]
    public async Task Obtener_ComprobanteEnRevision_VendedorVeComprobanteYPlazoDe48Horas()
    {
        // Act
        var pago = await ObtenerComo(VendedorId, Datos(EstadosTransaccion.ComprobanteEnviado));

        // Assert
        pago.Rol.Should().Be(RolesPedido.Vendedor);
        pago.Estado.Should().Be(EstadosPagoPedido.ComprobanteEnviado);
        pago.Comprobante.Should().Be(new ComprobantePagoDto(UrlPdf, "application/pdf", "3f2a.pdf", SubidoEn));
        pago.VenceEn.Should().Be(SubidoEn.AddHours(48));
        pago.MotivoRechazo.Should().BeNull();
    }

    [Fact]
    public async Task Obtener_Confirmado_SinPlazo()
    {
        // Act
        var pago = await ObtenerComo(CompradorId, Datos(EstadosTransaccion.Confirmada,
            "https://media.cardzone.hn/comprobantes/c01/a.JPG"));

        // Assert
        pago.Estado.Should().Be(EstadosPagoPedido.Confirmado);
        pago.Comprobante!.TipoContenido.Should().Be("image/jpeg");
        pago.VenceEn.Should().BeNull();
    }

    [Fact]
    public async Task Obtener_Rechazado_DevuelveMotivoDelHistorial()
    {
        // Act
        var pago = await ObtenerComo(CompradorId,
            Datos(EstadosTransaccion.Rechazada, nota: "Comprobante rechazado: El monto no coincide"));

        // Assert
        pago.Estado.Should().Be(EstadosPagoPedido.Rechazado);
        pago.MotivoRechazo.Should().Be("El monto no coincide");
        pago.VenceEn.Should().BeNull();
    }

    [Fact]
    public async Task Obtener_RechazadoSinMotivo_MotivoNulo()
    {
        // Act
        var pago = await ObtenerComo(CompradorId, Datos(EstadosTransaccion.Rechazada, nota: "Comprobante rechazado"));

        // Assert
        pago.MotivoRechazo.Should().BeNull();
    }

    [Fact]
    public async Task Obtener_UsuarioAjeno_LanzaForbidden()
    {
        // Act
        var act = () => ObtenerComo(AjenoId, Datos(null));

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Obtener_PedidoInexistente_LanzaNotFound()
    {
        // Act
        var act = () => ObtenerComo(CompradorId, null);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
