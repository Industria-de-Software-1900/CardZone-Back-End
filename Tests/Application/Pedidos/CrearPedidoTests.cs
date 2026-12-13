using Application.Common.Interfaces;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using Application.Features.Pedidos.Services;
using Application.Features.Pedidos.Validators;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Pedidos;

/// <summary>HU-05.1: crear pedido al precio publicado o de una oferta aceptada.</summary>
public class CrearPedidoTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid CompradorId = Guid.Parse("05100000-0000-0000-0000-000000000001");
    private static readonly Guid VendedorId = Guid.Parse("05100000-0000-0000-0000-000000000002");

    private readonly Mock<IPedidoWriteRepository> _repositoryMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly CrearPedido _useCase;
    private readonly Publicacion _publicacion;
    private Pedido? _agregado;
    private HistorialEstadoPedido? _historial;

    public CrearPedidoTests()
    {
        _publicacion = new Publicacion
        {
            Id = Guid.NewGuid(), VendedorId = VendedorId, Titulo = "Charizard", Modalidad = ModalidadesPublicacion.Venta,
            Precio = 1500m, CostoEnvio = 120m, Estado = EstadosPublicacion.Activa,
            MetodosPago = [MetodosPagoPublicacion.Transferencia, MetodosPagoPublicacion.Efectivo],
            TipoEntrega = [TiposEntregaPublicacion.EnPersona, TiposEntregaPublicacion.Encomienda]
        };

        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(CompradorId);
        _repositoryMock.Setup(r => r.BloquearPublicacionAsync(_publicacion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_publicacion);
        _repositoryMock.Setup(r => r.Agregar(It.IsAny<Pedido>())).Callback<Pedido>(p => _agregado = p);
        _repositoryMock.Setup(r => r.AgregarHistorial(It.IsAny<HistorialEstadoPedido>())).Callback<HistorialEstadoPedido>(h => _historial = h);
        _unitOfWorkMock
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((operacion, ct) => operacion(ct));

        _useCase = new CrearPedido(new CrearPedidoRequestValidator(), _repositoryMock.Object, _currentUserMock.Object,
            _unitOfWorkMock.Object, new FakeTimeProvider(Ahora));
    }

    private CrearPedidoRequest Encomienda() =>
        new(_publicacion.Id, MetodosPagoPublicacion.Transferencia, TiposEntregaPublicacion.Encomienda, null);

    private void VerificarSinGuardar()
    {
        _repositoryMock.Verify(r => r.Agregar(It.IsAny<Pedido>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Crear_PrecioPublicadoConEncomienda_ReservaYCalculaElTotal()
    {
        // Act
        var respuesta = await _useCase.EjecutarAsync(Encomienda());

        // Assert
        respuesta.Estado.Should().Be(EstadosPedido.Pendiente);
        respuesta.Precio.Should().Be(1500m);
        respuesta.CostoEntrega.Should().Be(120m);
        respuesta.Total.Should().Be(1620m);
        respuesta.MetodoPago.Should().Be(MetodosPagoPublicacion.Transferencia);
        _publicacion.Estado.Should().Be(EstadosPublicacion.EnNegociacion);
        _agregado!.CompradorId.Should().Be(CompradorId);
        _agregado.OfertaId.Should().BeNull();
        _historial!.EstadoNuevo.Should().Be(EstadosPedido.Pendiente);
        _unitOfWorkMock.Verify(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CrearDesdeOferta_UsaElPrecioAcordadoYElComprador()
    {
        // Arrange
        var ofertaId = Guid.NewGuid();
        var otroComprador = Guid.NewGuid();

        // Act
        var respuesta = await _useCase.EjecutarDesdeOfertaAsync(otroComprador,
            new CrearPedidoRequest(_publicacion.Id, MetodosPagoPublicacion.Efectivo, TiposEntregaPublicacion.EnPersona, "Parque central"),
            new OfertaAceptada(ofertaId, 1200m));

        // Assert
        respuesta.Precio.Should().Be(1200m);
        respuesta.Total.Should().Be(1200m);
        _agregado!.OfertaId.Should().Be(ofertaId);
        _agregado.CompradorId.Should().Be(otroComprador);
        _currentUserMock.Verify(c => c.ObtenerUsuarioIdObligatorio(), Times.Never);
    }

    [Theory]
    [InlineData(MetodosPagoPublicacion.Efectivo, TiposEntregaPublicacion.Encomienda, null)]
    [InlineData(MetodosPagoPublicacion.ContraEntrega, TiposEntregaPublicacion.EnPersona, "Parque central")]
    [InlineData(MetodosPagoPublicacion.Transferencia, TiposEntregaPublicacion.EnPersona, null)]
    [InlineData(MetodosPagoPublicacion.Transferencia, TiposEntregaPublicacion.EnPersona, "ab")]
    [InlineData("Bitcoin", TiposEntregaPublicacion.Encomienda, null)]
    [InlineData(MetodosPagoPublicacion.Transferencia, "Dron", null)]
    public async Task Crear_DatosInvalidos_LanzaValidationException(string metodo, string entrega, string? punto)
    {
        // Act
        var act = () => _useCase.EjecutarAsync(new CrearPedidoRequest(_publicacion.Id, metodo, entrega, punto));

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        _repositoryMock.Verify(r => r.BloquearPublicacionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Crear_PuntoDeEncuentroMuyLargo_LanzaValidationException()
    {
        // Act
        var act = () => _useCase.EjecutarAsync(new CrearPedidoRequest(_publicacion.Id, MetodosPagoPublicacion.Efectivo,
            TiposEntregaPublicacion.EnPersona, new string('x', 201)));

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Crear_SinPublicacion_LanzaValidationException()
    {
        // Act
        var act = () => _useCase.EjecutarAsync(Encomienda() with { PublicacionId = Guid.Empty });

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Crear_PublicacionInexistente_LanzaNotFound()
    {
        // Act
        var act = () => _useCase.EjecutarAsync(Encomienda() with { PublicacionId = Guid.NewGuid() });

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
        VerificarSinGuardar();
    }

    [Fact]
    public async Task Crear_AnuncioPropio_LanzaDomainException()
    {
        // Arrange
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(VendedorId);

        // Act
        var act = () => _useCase.EjecutarAsync(Encomienda());

        // Assert
        await act.Should().ThrowAsync<DomainException>();
        VerificarSinGuardar();
    }

    [Fact]
    public async Task Crear_PublicacionYaReservada_LanzaConflicto()
    {
        // Arrange
        _publicacion.Estado = EstadosPublicacion.EnNegociacion;

        // Act
        var act = () => _useCase.EjecutarAsync(Encomienda());

        // Assert
        (await act.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(Publicacion.CodigoNoDisponible);
        VerificarSinGuardar();
    }

    [Fact]
    public async Task Crear_MetodoQueElVendedorNoAcepta_LanzaReglaNegocio()
    {
        // Act
        var act = () => _useCase.EjecutarAsync(new CrearPedidoRequest(_publicacion.Id, MetodosPagoPublicacion.ContraEntrega,
            TiposEntregaPublicacion.Encomienda, null));

        // Assert
        (await act.Should().ThrowAsync<ReglaNegocioException>()).Which.Codigo.Should().Be(Publicacion.CodigoMetodoNoAceptado);
        VerificarSinGuardar();
    }
}
