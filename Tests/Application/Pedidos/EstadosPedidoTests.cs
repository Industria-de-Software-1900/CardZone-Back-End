using Application.Common.Interfaces;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using Application.Features.Pedidos.Services;
using Application.Features.Pedidos.Validators;
using Application.Features.Resenas.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Pedidos;

/// <summary>HU-05.2: enviar, confirmar recibido, cancelar y cierre automático a los 7 días.</summary>
public class EstadosPedidoTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid CompradorId = Guid.Parse("05200000-0000-0000-0000-000000000001");
    private static readonly Guid VendedorId = Guid.Parse("05200000-0000-0000-0000-000000000002");

    private readonly Mock<IPedidoWriteRepository> _repositoryMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IResumenCalificacionesService> _resumenMock = new();
    private readonly FakeTimeProvider _tiempo = new(Ahora);
    private readonly List<HistorialEstadoPedido> _historial = [];
    private readonly Publicacion _publicacion;
    private readonly Pedido _pedido;
    private readonly ObtenedorPedido _obtenedor;
    private readonly CompletadorPedido _completador;

    public EstadosPedidoTests()
    {
        _publicacion = new Publicacion { Id = Guid.NewGuid(), VendedorId = VendedorId, Estado = EstadosPublicacion.EnNegociacion };
        _pedido = new Pedido
        {
            Id = Guid.NewGuid(), PublicacionId = _publicacion.Id, CompradorId = CompradorId, VendedorId = VendedorId,
            Estado = EstadosPedido.Pagado, MetodoPago = MetodosPagoPublicacion.Transferencia,
            TipoEntrega = TiposEntregaPublicacion.Encomienda, Precio = 1000m
        };

        _repositoryMock.Setup(r => r.ObtenerPedidoAsync(_pedido.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_pedido);
        _repositoryMock.Setup(r => r.ObtenerPublicacionAsync(_publicacion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_publicacion);
        _repositoryMock.Setup(r => r.AgregarHistorial(It.IsAny<HistorialEstadoPedido>())).Callback<HistorialEstadoPedido>(_historial.Add);
        _unitOfWorkMock
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((operacion, ct) => operacion(ct));
        ComoUsuario(VendedorId);

        _obtenedor = new ObtenedorPedido(_repositoryMock.Object, _currentUserMock.Object);
        _completador = new CompletadorPedido(_repositoryMock.Object, _resumenMock.Object, _unitOfWorkMock.Object, _tiempo);
    }

    private void ComoUsuario(Guid usuarioId) =>
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);

    private EnviarPedido Enviar() =>
        new(new EnviarPedidoRequestValidator(), _obtenedor, _repositoryMock.Object, _unitOfWorkMock.Object, _tiempo);

    private CancelarPedido Cancelar() =>
        new(new CancelarPedidoRequestValidator(), _obtenedor, _repositoryMock.Object, _unitOfWorkMock.Object, _tiempo);

    private void VerificarGuardado(Times veces) =>
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), veces);

    // ---------- Enviar ----------

    [Fact]
    public async Task Enviar_VendedorConGuia_QuedaEnviadoYGuardaHistorial()
    {
        // Act
        var respuesta = await Enviar().EjecutarAsync(_pedido.Id, new EnviarPedidoRequest("GU-123", null));

        // Assert
        respuesta.Estado.Should().Be(EstadosPedido.Enviado);
        respuesta.NumeroGuia.Should().Be("GU-123");
        _historial.Should().ContainSingle(h => h.EstadoNuevo == EstadosPedido.Enviado);
        VerificarGuardado(Times.Once());
    }

    [Fact]
    public async Task Enviar_Comprador_LanzaForbidden()
    {
        // Arrange
        ComoUsuario(CompradorId);

        // Act
        var act = () => Enviar().EjecutarAsync(_pedido.Id, new EnviarPedidoRequest("GU-123", null));

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
        VerificarGuardado(Times.Never());
    }

    [Fact]
    public async Task Enviar_PedidoInexistente_LanzaNotFound()
    {
        // Act
        var act = () => Enviar().EjecutarAsync(Guid.NewGuid(), new EnviarPedidoRequest("GU-123", null));

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Enviar_YaEnviado_LanzaTransicionInvalida()
    {
        // Arrange
        _pedido.Estado = EstadosPedido.Enviado;

        // Act
        var act = () => Enviar().EjecutarAsync(_pedido.Id, new EnviarPedidoRequest("GU-123", null));

        // Assert
        (await act.Should().ThrowAsync<ReglaNegocioException>()).Which.Codigo.Should().Be(Pedido.CodigoTransicionInvalida);
        VerificarGuardado(Times.Never());
    }

    [Theory]
    [InlineData("ftp://guias/1.png")]
    [InlineData("no es url")]
    public async Task Enviar_EnlaceDeGuiaInvalido_LanzaValidationException(string url)
    {
        // Act
        var act = () => Enviar().EjecutarAsync(_pedido.Id, new EnviarPedidoRequest("GU-123", url));

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        _repositoryMock.Verify(r => r.ObtenerPedidoAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Enviar_NumeroDeGuiaMuyLargo_LanzaValidationException()
    {
        // Act
        var act = () => Enviar().EjecutarAsync(_pedido.Id, new EnviarPedidoRequest(new string('9', 61), null));

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    // ---------- Confirmar recibido ----------

    [Fact]
    public async Task ConfirmarRecibido_Comprador_CompletaVendePublicacionYActualizaVentas()
    {
        // Arrange
        _pedido.Estado = EstadosPedido.Enviado;
        ComoUsuario(CompradorId);
        var secuencia = new List<string>();
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => secuencia.Add("guardar")).ReturnsAsync(1);
        _resumenMock.Setup(r => r.RecalcularAsync(VendedorId, RolesResena.Vendedor, It.IsAny<CancellationToken>()))
            .Callback(() => secuencia.Add("recalcular")).Returns(Task.CompletedTask);

        // Act
        var respuesta = await new ConfirmarRecibidoPedido(_obtenedor, _completador).EjecutarAsync(_pedido.Id);

        // Assert
        respuesta.Estado.Should().Be(EstadosPedido.Completado);
        _publicacion.Estado.Should().Be(EstadosPublicacion.Vendida);
        _historial.Select(h => h.EstadoNuevo).Should().Equal(EstadosPedido.Recibido, EstadosPedido.Completado);
        secuencia.Should().Equal("guardar", "recalcular");
    }

    [Fact]
    public async Task ConfirmarRecibido_Vendedor_LanzaForbidden()
    {
        // Arrange
        _pedido.Estado = EstadosPedido.Enviado;

        // Act
        var act = () => new ConfirmarRecibidoPedido(_obtenedor, _completador).EjecutarAsync(_pedido.Id);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
        _publicacion.Estado.Should().Be(EstadosPublicacion.EnNegociacion);
    }

    [Fact]
    public async Task ConfirmarRecibido_SinEnviar_LanzaTransicionInvalidaSinVender()
    {
        // Arrange
        ComoUsuario(CompradorId);

        // Act
        var act = () => new ConfirmarRecibidoPedido(_obtenedor, _completador).EjecutarAsync(_pedido.Id);

        // Assert
        (await act.Should().ThrowAsync<ReglaNegocioException>()).Which.Codigo.Should().Be(Pedido.CodigoTransicionInvalida);
        _publicacion.Estado.Should().Be(EstadosPublicacion.EnNegociacion);
        VerificarGuardado(Times.Never());
    }

    // ---------- Cancelar ----------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancelar_CompradorOVendedor_CancelaYLiberaLaPublicacion(bool comoComprador)
    {
        // Arrange
        ComoUsuario(comoComprador ? CompradorId : VendedorId);

        // Act
        var respuesta = await Cancelar().EjecutarAsync(_pedido.Id, new CancelarPedidoRequest("Sin stock"));

        // Assert
        respuesta.Estado.Should().Be(EstadosPedido.Cancelado);
        _publicacion.Estado.Should().Be(EstadosPublicacion.Activa);
        _historial.Should().ContainSingle(h => h.EstadoNuevo == EstadosPedido.Cancelado);
        VerificarGuardado(Times.Once());
    }

    [Fact]
    public async Task Cancelar_Tercero_LanzaForbidden()
    {
        // Arrange
        ComoUsuario(Guid.NewGuid());

        // Act
        var act = () => Cancelar().EjecutarAsync(_pedido.Id, new CancelarPedidoRequest(null));

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Cancelar_YaEnviado_LanzaTransicionInvalidaYNoLiberaPublicacion()
    {
        // Arrange
        _pedido.Estado = EstadosPedido.Enviado;

        // Act
        var act = () => Cancelar().EjecutarAsync(_pedido.Id, new CancelarPedidoRequest(null));

        // Assert
        await act.Should().ThrowAsync<ReglaNegocioException>();
        _publicacion.Estado.Should().Be(EstadosPublicacion.EnNegociacion);
        VerificarGuardado(Times.Never());
    }

    [Fact]
    public async Task Cancelar_MotivoMuyLargo_LanzaValidationException()
    {
        // Act
        var act = () => Cancelar().EjecutarAsync(_pedido.Id,
            new CancelarPedidoRequest(new string('x', CancelarPedidoRequestValidator.LongitudMaximaMotivo + 1)));

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    // ---------- Cierre automático ----------

    [Fact]
    public async Task CompletarSinConfirmar_BuscaLosEnviadosHace7DiasYLosCompletaSinUsuario()
    {
        // Arrange
        _pedido.Estado = EstadosPedido.Enviado;
        _repositoryMock.Setup(r => r.ListarEnEntregaDesdeAntesDeAsync(Ahora.AddDays(-7), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([_pedido]);
        var useCase = new CompletarPedidosSinConfirmar(_repositoryMock.Object, _completador, _tiempo,
            NullLogger<CompletarPedidosSinConfirmar>.Instance);

        // Act
        var completados = await useCase.EjecutarAsync();

        // Assert
        completados.Should().Be(1);
        _pedido.Estado.Should().Be(EstadosPedido.Completado);
        _publicacion.Estado.Should().Be(EstadosPublicacion.Vendida);
        _historial.Should().OnlyContain(h => h.UsuarioId == null);
    }

    [Fact]
    public async Task CompletarSinConfirmar_UnPedidoFalla_SigueConLosDemas()
    {
        // Arrange
        var malo = new Pedido { Id = Guid.NewGuid(), Estado = EstadosPedido.Enviado };
        var bueno = new Pedido { Id = Guid.NewGuid(), Estado = EstadosPedido.Enviado };
        _repositoryMock.Setup(r => r.ListarEnEntregaDesdeAntesDeAsync(It.IsAny<DateTimeOffset>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([malo, bueno]);
        var completador = new Mock<ICompletadorPedido>();
        completador.Setup(c => c.CompletarAsync(malo, null, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var useCase = new CompletarPedidosSinConfirmar(_repositoryMock.Object, completador.Object, _tiempo,
            NullLogger<CompletarPedidosSinConfirmar>.Instance);

        // Act
        var completados = await useCase.EjecutarAsync();

        // Assert
        completados.Should().Be(1);
        completador.Verify(c => c.CompletarAsync(bueno, null, It.IsAny<CancellationToken>()), Times.Once);
    }
}
