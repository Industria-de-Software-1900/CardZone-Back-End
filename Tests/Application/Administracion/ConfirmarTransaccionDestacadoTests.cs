using Application.Common.Interfaces;
using Application.Features.Administracion.Interfaces;
using Application.Features.Administracion.Services;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Administracion;

/// <summary>HU-15.1: confirmar el pago de un destacado activa el destacado y detalla la auditoría.</summary>
public class ConfirmarTransaccionDestacadoTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid AdminId = Guid.Parse("15100000-0000-0000-0000-000000000001");

    private readonly Mock<IDestacadoWriteRepository> _repositoryMock = new();
    private readonly Mock<IContextoAuditoriaAdmin> _auditoriaMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly ConfirmarTransaccionDestacado _useCase;

    private readonly Transaccion _transaccion =
        Transaccion.CrearCobroDestacado(Guid.NewGuid(), 45m, MetodosPagoPublicacion.Transferencia, "https://cdn/c.png", Ahora.AddDays(-1));
    private readonly Destacado _destacado;

    public ConfirmarTransaccionDestacadoTests()
    {
        _destacado = Destacado.Crear(Guid.NewGuid(), 2, _transaccion.Id);
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(AdminId);
        _repositoryMock.Setup(r => r.ObtenerTransaccionAsync(_transaccion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_transaccion);
        _repositoryMock.Setup(r => r.ObtenerPorTransaccionAsync(_transaccion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_destacado);
        _repositoryMock.Setup(r => r.ObtenerDiasPaqueteAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(7);

        _useCase = new ConfirmarTransaccionDestacado(_repositoryMock.Object, _auditoriaMock.Object,
            _currentUserMock.Object, _unitOfWorkMock.Object, new FakeTimeProvider(Ahora));
    }

    private void VerificarSinGuardar() =>
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);

    [Fact]
    public async Task Confirmar_DestacadoPorConfirmar_ConfirmaTransaccionYActivaDestacado()
    {
        // Act
        var respuesta = await _useCase.EjecutarAsync(_transaccion.Id);

        // Assert
        respuesta.EstadoTransaccion.Should().Be(EstadosTransaccion.Confirmada);
        respuesta.DestacadoId.Should().Be(_destacado.Id);
        respuesta.Inicio.Should().Be(Ahora);
        respuesta.Fin.Should().Be(Ahora.AddDays(7));
        _transaccion.ConfirmadaPor.Should().Be(AdminId);
        _destacado.Estado.Should().Be(EstadosDestacado.Activo);
        _auditoriaMock.Verify(a => a.Detallar(_transaccion.Id.ToString(),
            It.Is<object>(o => o.ToString()!.Contains(EstadosTransaccion.ComprobanteEnviado)),
            It.Is<object>(o => o.ToString()!.Contains(EstadosTransaccion.Confirmada))), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Confirmar_TransaccionInexistente_LanzaNotFound()
    {
        // Act
        var act = () => _useCase.EjecutarAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
        VerificarSinGuardar();
    }

    [Fact]
    public async Task Confirmar_TransaccionDePedido_LanzaConflictoEstado()
    {
        // Arrange
        var pedido = new global::Core.Entities.Pedido
        {
            Id = Guid.NewGuid(), CompradorId = Guid.NewGuid(), VendedorId = Guid.NewGuid(),
            MetodoPago = MetodosPagoPublicacion.Transferencia, Total = 100m
        };
        var pagoPedido = Transaccion.CrearPagoConComprobante(pedido, "https://cdn/p.png", Ahora);
        _repositoryMock.Setup(r => r.ObtenerTransaccionAsync(pagoPedido.Id, It.IsAny<CancellationToken>())).ReturnsAsync(pagoPedido);

        // Act
        var act = () => _useCase.EjecutarAsync(pagoPedido.Id);

        // Assert
        await act.Should().ThrowAsync<ConflictoEstadoException>();
        VerificarSinGuardar();
    }

    [Fact]
    public async Task Confirmar_SinDestacadoAsociado_LanzaNotFound()
    {
        // Arrange
        _repositoryMock.Setup(r => r.ObtenerPorTransaccionAsync(_transaccion.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Destacado?)null);

        // Act
        var act = () => _useCase.EjecutarAsync(_transaccion.Id);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
        VerificarSinGuardar();
    }

    [Fact]
    public async Task Confirmar_PublicacionConDestacadoActivo_LanzaDestacadoActivo()
    {
        // Arrange
        _repositoryMock.Setup(r => r.ExisteActivoAsync(_destacado.PublicacionId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        var act = () => _useCase.EjecutarAsync(_transaccion.Id);

        // Assert
        (await act.Should().ThrowAsync<ConflictoEstadoException>())
            .Which.Codigo.Should().Be(ConflictoEstadoException.DestacadoActivo);
        _transaccion.Estado.Should().Be(EstadosTransaccion.ComprobanteEnviado);
        VerificarSinGuardar();
    }

    [Fact]
    public async Task Confirmar_TransaccionYaConfirmada_LanzaConflictoEstado()
    {
        // Arrange
        _transaccion.ConfirmarPorAdministrador(AdminId, Ahora.AddHours(-1));

        // Act
        var act = () => _useCase.EjecutarAsync(_transaccion.Id);

        // Assert
        await act.Should().ThrowAsync<ConflictoEstadoException>();
        VerificarSinGuardar();
    }
}
