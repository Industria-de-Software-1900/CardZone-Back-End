using Application.Common.Interfaces;
using Application.Features.Pagos.Interfaces;
using Application.Features.Pagos.Services;
using CardZone.Tests.Fakes;
using Core.Constants;
using Core.Entities;
using Core.Events;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using static CardZone.Tests.Application.Pagos.PagosDePrueba;

namespace CardZone.Tests.Application.Pagos;

/// <summary>HU-10.1: subir comprobante, confirmación (pedido a Pagado) y rechazo (el pedido no avanza).</summary>
public class PagoPorTransferenciaServiceTests
{
    private readonly Mock<IPagoWriteRepository> _writeRepoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IPublicadorEventos> _eventosMock = new();
    private readonly AlmacenamientoArchivosEnMemoria _almacenamiento = new();
    private readonly List<Transaccion> _transaccionesAgregadas = [];
    private readonly List<HistorialEstadoPedido> _historial = [];
    private readonly PagoPorTransferenciaService _service;

    public PagoPorTransferenciaServiceTests()
    {
        _writeRepoMock.Setup(r => r.AgregarTransaccion(It.IsAny<Transaccion>()))
            .Callback<Transaccion>(_transaccionesAgregadas.Add);
        _writeRepoMock.Setup(r => r.AgregarHistorial(It.IsAny<HistorialEstadoPedido>()))
            .Callback<HistorialEstadoPedido>(_historial.Add);

        _service = new PagoPorTransferenciaService(
            _writeRepoMock.Object, _almacenamiento, _unitOfWorkMock.Object, new FakeTimeProvider(Ahora), _eventosMock.Object);
    }

    private void ConUltimoPago(Transaccion? pago) =>
        _writeRepoMock.Setup(r => r.ObtenerUltimoPagoAsync(PedidoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pago);

    private void VerificarSinEventos() => _eventosMock.VerifyNoOtherCalls();

    private void VerificarGuardo(Times veces) =>
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), veces);

    // ---------- Subir comprobante ----------

    [Fact]
    public async Task RegistrarComprobante_SinPagoPrevio_GuardaArchivoYCreaPagoEnRevision()
    {
        // Arrange
        ConUltimoPago(null);
        var pedido = Pedido();

        // Act
        await _service.RegistrarComprobanteAsync(pedido, Pdf());

        // Assert
        var (url, archivo) = _almacenamiento.Archivos.Single();
        archivo.Carpeta.Should().Be($"comprobantes/{PedidoId}");
        archivo.ContentType.Should().Be("application/pdf");
        archivo.Bytes.Should().Equal(BytesPdf);

        var pago = _transaccionesAgregadas.Should().ContainSingle().Subject;
        pago.Estado.Should().Be(EstadosTransaccion.ComprobanteEnviado);
        pago.Concepto.Should().Be(EstadosTransaccion.ConceptoPedido);
        pago.UsuarioId.Should().Be(CompradorId);
        pago.PedidoId.Should().Be(PedidoId);
        pago.Monto.Should().Be(2500m);
        pago.Metodo.Should().Be(MetodosPagoPublicacion.Transferencia);
        pago.ComprobanteUrl.Should().Be(url);
        pago.CreadaEn.Should().Be(Ahora);
        pedido.Estado.Should().Be(EstadosPedido.Pendiente);
        VerificarGuardo(Times.Once());
        _eventosMock.Verify(e => e.PublicarAsync(
            new ComprobantePagoEnviado(PedidoId, CompradorId, VendedorId, Ahora), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegistrarComprobante_TrasUnRechazo_PermiteSubirOtro()
    {
        // Arrange
        var rechazado = PagoEnRevision();
        rechazado.Rechazar();
        ConUltimoPago(rechazado);

        // Act
        await _service.RegistrarComprobanteAsync(Pedido(), Jpeg());

        // Assert
        _transaccionesAgregadas.Should().ContainSingle(t => t.Estado == EstadosTransaccion.ComprobanteEnviado);
        VerificarGuardo(Times.Once());
    }

    [Fact]
    public async Task RegistrarComprobante_ConComprobanteEnRevision_LanzaConflictoSinSubir()
    {
        // Arrange
        ConUltimoPago(PagoEnRevision());

        // Act
        var act = () => _service.RegistrarComprobanteAsync(Pedido(), Jpeg());

        // Assert
        await act.Should().ThrowAsync<ConflictoEstadoException>().WithMessage("*espera a que el vendedor*");
        _almacenamiento.Archivos.Should().BeEmpty();
        VerificarGuardo(Times.Never());
        VerificarSinEventos();
    }

    [Fact]
    public async Task RegistrarComprobante_PagoYaConfirmado_LanzaConflicto()
    {
        // Arrange
        var confirmado = PagoEnRevision();
        confirmado.Confirmar(VendedorId, Ahora);
        ConUltimoPago(confirmado);

        // Act
        var act = () => _service.RegistrarComprobanteAsync(Pedido(), Jpeg());

        // Assert
        await act.Should().ThrowAsync<ConflictoEstadoException>().WithMessage("*ya fue confirmado*");
        VerificarGuardo(Times.Never());
        VerificarSinEventos();
    }

    [Fact]
    public async Task RegistrarComprobante_PedidoNoPendiente_LanzaConflicto()
    {
        // Act
        var act = () => _service.RegistrarComprobanteAsync(Pedido(EstadosPedido.Cancelado), Jpeg());

        // Assert
        await act.Should().ThrowAsync<ConflictoEstadoException>();
        _almacenamiento.Archivos.Should().BeEmpty();
    }

    [Fact]
    public async Task RegistrarComprobante_PedidoContraEntrega_LanzaReglaNegocio()
    {
        // Act
        var act = () => _service.RegistrarComprobanteAsync(Pedido(metodoPago: MetodosPagoPublicacion.ContraEntrega), Jpeg());

        // Assert
        (await act.Should().ThrowAsync<ReglaNegocioException>())
            .Which.Codigo.Should().Be(global::Core.Entities.Pedido.CodigoMetodoSinComprobante);
        VerificarGuardo(Times.Never());
        VerificarSinEventos();
    }

    [Fact]
    public async Task RegistrarComprobante_FallaLaBaseDeDatos_EliminaElArchivoSubido()
    {
        // Arrange
        ConUltimoPago(null);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("BD caída"));

        // Act
        var act = () => _service.RegistrarComprobanteAsync(Pedido(), Jpeg());

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _almacenamiento.Archivos.Should().BeEmpty();
        _almacenamiento.Eliminados.Should().ContainSingle();
        VerificarSinEventos();
    }

    // ---------- Confirmación ----------

    [Fact]
    public async Task Confirmar_ComprobanteEnRevision_ConfirmaPagoYPasaPedidoAPagado()
    {
        // Arrange
        var pago = PagoEnRevision();
        ConUltimoPago(pago);
        var pedido = Pedido();

        // Act
        await _service.ConfirmarAsync(pedido, VendedorId);

        // Assert
        pago.Estado.Should().Be(EstadosTransaccion.Confirmada);
        pago.ConfirmadaEn.Should().Be(Ahora);
        pago.ConfirmadaPor.Should().Be(VendedorId);
        pedido.Estado.Should().Be(EstadosPedido.Pagado);
        pedido.ActualizadoEn.Should().Be(Ahora);

        var registro = _historial.Should().ContainSingle().Subject;
        registro.EstadoAnterior.Should().Be(EstadosPedido.Pendiente);
        registro.EstadoNuevo.Should().Be(EstadosPedido.Pagado);
        registro.UsuarioId.Should().Be(VendedorId);
        registro.Nota.Should().Be(global::Core.Entities.Pedido.NotaComprobanteConfirmado);
        VerificarGuardo(Times.Once());
        _eventosMock.Verify(e => e.PublicarAsync(
            new PagoConfirmado(PedidoId, CompradorId, VendedorId, Ahora), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Confirmar_PlazoVencido_AunPermiteConfirmar()
    {
        // Arrange
        var pago = PagoEnRevision(Ahora.AddHours(-72));
        ConUltimoPago(pago);
        var pedido = Pedido();

        // Act
        await _service.ConfirmarAsync(pedido, VendedorId);

        // Assert
        pedido.Estado.Should().Be(EstadosPedido.Pagado);
    }

    [Fact]
    public async Task Confirmar_SinComprobante_LanzaConflictoYNoAvanzaPedido()
    {
        // Arrange
        ConUltimoPago(null);
        var pedido = Pedido();

        // Act
        var act = () => _service.ConfirmarAsync(pedido, VendedorId);

        // Assert
        await act.Should().ThrowAsync<ConflictoEstadoException>().WithMessage("*No hay un comprobante pendiente*");
        pedido.Estado.Should().Be(EstadosPedido.Pendiente);
        VerificarGuardo(Times.Never());
        VerificarSinEventos();
    }

    [Fact]
    public async Task Confirmar_ComprobanteYaRechazado_LanzaConflicto()
    {
        // Arrange
        var rechazado = PagoEnRevision();
        rechazado.Rechazar();
        ConUltimoPago(rechazado);

        // Act
        var act = () => _service.ConfirmarAsync(Pedido(), VendedorId);

        // Assert
        await act.Should().ThrowAsync<ConflictoEstadoException>();
        VerificarGuardo(Times.Never());
        VerificarSinEventos();
    }

    [Fact]
    public async Task Confirmar_PedidoYaPagado_LanzaConflicto()
    {
        // Act
        var act = () => _service.ConfirmarAsync(Pedido(EstadosPedido.Pagado), VendedorId);

        // Assert
        await act.Should().ThrowAsync<ConflictoEstadoException>();
        VerificarGuardo(Times.Never());
        VerificarSinEventos();
    }

    // ---------- Rechazo ----------

    [Fact]
    public async Task Rechazar_ComprobanteEnRevision_RechazaPagoYPedidoNoAvanza()
    {
        // Arrange
        var pago = PagoEnRevision();
        ConUltimoPago(pago);
        var pedido = Pedido();

        // Act
        await _service.RechazarAsync(pedido, VendedorId, "  El monto no coincide ");

        // Assert
        pago.Estado.Should().Be(EstadosTransaccion.Rechazada);
        pago.ConfirmadaEn.Should().BeNull();
        pedido.Estado.Should().Be(EstadosPedido.Pendiente);

        var registro = _historial.Should().ContainSingle().Subject;
        registro.EstadoAnterior.Should().Be(EstadosPedido.Pendiente);
        registro.EstadoNuevo.Should().Be(EstadosPedido.Pendiente);
        registro.UsuarioId.Should().Be(VendedorId);
        registro.Nota.Should().Be("Comprobante rechazado: El monto no coincide");
        NotaRechazoPago.ExtraerMotivo(registro.Nota).Should().Be("El monto no coincide");
        VerificarGuardo(Times.Once());
        _eventosMock.Verify(e => e.PublicarAsync(
            new PagoRechazado(PedidoId, CompradorId, VendedorId, "  El monto no coincide ", Ahora),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Rechazar_SinMotivo_GuardaNotaSinMotivo()
    {
        // Arrange
        ConUltimoPago(PagoEnRevision());

        // Act
        await _service.RechazarAsync(Pedido(), VendedorId, null);

        // Assert
        _historial.Single().Nota.Should().Be(NotaRechazoPago.Prefijo);
    }

    [Fact]
    public async Task Rechazar_SinComprobanteEnRevision_LanzaConflicto()
    {
        // Arrange
        var confirmado = PagoEnRevision();
        confirmado.Confirmar(VendedorId, Ahora);
        ConUltimoPago(confirmado);

        // Act
        var act = () => _service.RechazarAsync(Pedido(), VendedorId, "x");

        // Assert
        await act.Should().ThrowAsync<ConflictoEstadoException>();
        _historial.Should().BeEmpty();
        VerificarGuardo(Times.Never());
        VerificarSinEventos();
    }
}
