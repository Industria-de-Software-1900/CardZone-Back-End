using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Interfaces;
using Application.Features.Pagos.Services;
using Application.Features.Pagos.Validators;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using FluentAssertions;
using FluentValidation;
using Moq;
using static CardZone.Tests.Application.Pagos.PagosDePrueba;

namespace CardZone.Tests.Application.Pagos;

/// <summary>
/// HU-10.1: quién puede subir (solo el comprador), confirmar y rechazar (solo el vendedor);
/// validación al inicio y respuesta con el pago actualizado.
/// </summary>
public class CasosDeUsoPagoTests
{
    private readonly Mock<IPagoWriteRepository> _writeRepoMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IPagoService> _pagoServiceMock = new();
    private readonly Mock<IObtenerPago> _obtenerPagoMock = new();
    private readonly PagoPedidoResponse _respuesta =
        new(PedidoId, RolesPedido.Comprador, 2500m, EstadosPagoPedido.ComprobanteEnviado, null, null, null);
    private readonly Pedido _pedido = Pedido();
    private readonly SubirComprobante _subir;
    private readonly ConfirmarPago _confirmar;
    private readonly RechazarPago _rechazar;

    public CasosDeUsoPagoTests()
    {
        _writeRepoMock.Setup(r => r.ObtenerPedidoAsync(PedidoId, It.IsAny<CancellationToken>())).ReturnsAsync(_pedido);
        _obtenerPagoMock.Setup(o => o.EjecutarAsync(PedidoId, It.IsAny<CancellationToken>())).ReturnsAsync(_respuesta);

        var obtenedor = new ObtenedorPedidoParaPago(_writeRepoMock.Object, _currentUserMock.Object);
        _subir = new SubirComprobante(
            new SubirComprobanteRequestValidator(), obtenedor, _pagoServiceMock.Object, _obtenerPagoMock.Object);
        _confirmar = new ConfirmarPago(obtenedor, _pagoServiceMock.Object, _obtenerPagoMock.Object);
        _rechazar = new RechazarPago(
            new RechazarPagoRequestValidator(), obtenedor, _pagoServiceMock.Object, _obtenerPagoMock.Object);
    }

    private void ComoUsuario(Guid usuarioId) =>
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);

    private void VerificarSinOperarPago()
    {
        _pagoServiceMock.VerifyNoOtherCalls();
        _obtenerPagoMock.Verify(o => o.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- Subir comprobante ----------

    [Fact]
    public async Task SubirComprobante_CompradorConArchivoValido_RegistraYDevuelvePagoActualizado()
    {
        // Arrange
        ComoUsuario(CompradorId);
        var archivo = Pdf();

        // Act
        var resultado = await _subir.EjecutarAsync(new SubirComprobanteRequest(PedidoId, archivo));

        // Assert
        resultado.Should().BeSameAs(_respuesta);
        _pagoServiceMock.Verify(p => p.RegistrarComprobanteAsync(_pedido, archivo, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SubirComprobante_Vendedor_LanzaForbidden()
    {
        // Arrange
        ComoUsuario(VendedorId);

        // Act
        var act = () => _subir.EjecutarAsync(new SubirComprobanteRequest(PedidoId, Jpeg()));

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>().WithMessage("*Solo el comprador*");
        VerificarSinOperarPago();
    }

    [Fact]
    public async Task SubirComprobante_PedidoInexistente_LanzaNotFound()
    {
        // Arrange
        ComoUsuario(CompradorId);
        var otroPedido = Guid.NewGuid();

        // Act
        var act = () => _subir.EjecutarAsync(new SubirComprobanteRequest(otroPedido, Jpeg()));

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
        VerificarSinOperarPago();
    }

    [Fact]
    public async Task SubirComprobante_SinArchivo_LanzaValidationSinConsultarPedido()
    {
        // Arrange
        ComoUsuario(CompradorId);

        // Act
        var act = () => _subir.EjecutarAsync(new SubirComprobanteRequest(PedidoId, null));

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        _writeRepoMock.Verify(r => r.ObtenerPedidoAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        VerificarSinOperarPago();
    }

    [Fact]
    public async Task SubirComprobante_ArchivoDeMasDe5MB_LanzaValidation()
    {
        // Arrange
        ComoUsuario(CompradorId);
        var grande = new ArchivoSubido(new MemoryStream(BytesPdf), "c.pdf", "application/pdf",
            ValidadorArchivoComprobante.TamanoMaximoBytes + 1);

        // Act
        var act = () => _subir.EjecutarAsync(new SubirComprobanteRequest(PedidoId, grande));

        // Assert
        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.ErrorMessage.Contains("5 MB"));
        VerificarSinOperarPago();
    }

    // ---------- Confirmar ----------

    [Fact]
    public async Task ConfirmarPago_Vendedor_ConfirmaYDevuelvePagoActualizado()
    {
        // Arrange
        ComoUsuario(VendedorId);

        // Act
        var resultado = await _confirmar.EjecutarAsync(PedidoId);

        // Assert
        resultado.Should().BeSameAs(_respuesta);
        _pagoServiceMock.Verify(p => p.ConfirmarAsync(_pedido, VendedorId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [MemberData(nameof(NoVendedores))]
    public async Task ConfirmarPago_NoEsElVendedor_LanzaForbidden(Guid usuarioId)
    {
        // Arrange
        ComoUsuario(usuarioId);

        // Act
        var act = () => _confirmar.EjecutarAsync(PedidoId);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>().WithMessage("*Solo el vendedor*");
        VerificarSinOperarPago();
    }

    [Fact]
    public async Task ConfirmarPago_PedidoInexistente_LanzaNotFound()
    {
        // Arrange
        ComoUsuario(VendedorId);

        // Act
        var act = () => _confirmar.EjecutarAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
        VerificarSinOperarPago();
    }

    [Fact]
    public async Task ConfirmarPago_SinComprobantePendiente_PropagaConflicto()
    {
        // Arrange
        ComoUsuario(VendedorId);
        _pagoServiceMock.Setup(p => p.ConfirmarAsync(_pedido, VendedorId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictoEstadoException(ConflictoEstadoException.EstadoInvalido, "sin comprobante"));

        // Act
        var act = () => _confirmar.EjecutarAsync(PedidoId);

        // Assert
        await act.Should().ThrowAsync<ConflictoEstadoException>();
        _obtenerPagoMock.Verify(o => o.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- Rechazar ----------

    [Fact]
    public async Task RechazarPago_VendedorConMotivo_RechazaConElMotivo()
    {
        // Arrange
        ComoUsuario(VendedorId);

        // Act
        var resultado = await _rechazar.EjecutarAsync(PedidoId, new RechazarPagoRequest("No llegó la transferencia"));

        // Assert
        resultado.Should().BeSameAs(_respuesta);
        _pagoServiceMock.Verify(p => p.RechazarAsync(
            _pedido, VendedorId, "No llegó la transferencia", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RechazarPago_Comprador_LanzaForbidden()
    {
        // Arrange
        ComoUsuario(CompradorId);

        // Act
        var act = () => _rechazar.EjecutarAsync(PedidoId, new RechazarPagoRequest(null));

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
        VerificarSinOperarPago();
    }

    [Fact]
    public async Task RechazarPago_MotivoDemasiadoLargo_LanzaValidation()
    {
        // Arrange
        ComoUsuario(VendedorId);

        // Act
        var act = () => _rechazar.EjecutarAsync(PedidoId, new RechazarPagoRequest(new string('x', 278)));

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        VerificarSinOperarPago();
    }

    public static TheoryData<Guid> NoVendedores => new() { CompradorId, AjenoId };
}
