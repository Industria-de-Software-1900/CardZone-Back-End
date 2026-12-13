using Application.Common.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Application.Features.Ofertas.Services;
using Application.Features.Ofertas.Validators;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Ofertas;

/// <summary>
/// HU-07.2: flujo oferta → contraoferta → aceptación (crea el pedido al precio acordado), turnos, 409 de
/// ofertas respondidas o vencidas, idempotencia de aceptar y mensajes al chat. El repositorio guarda en listas.
/// </summary>
public class OfertasTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid CompradorId = Guid.Parse("07200000-0000-0000-0000-000000000001");
    private static readonly Guid VendedorId = Guid.Parse("07200000-0000-0000-0000-000000000002");
    private static readonly Guid OtroId = Guid.Parse("07200000-0000-0000-0000-000000000003");

    private readonly Mock<IOfertaRepository> _repositoryMock = new();
    private readonly Mock<IPublicadorChatOfertas> _chatMock = new();
    private readonly Mock<ICrearPedido> _crearPedidoMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly FakeTimeProvider _tiempo = new(Ahora);
    private readonly List<Oferta> _ofertas = [];
    private readonly List<Conversacion> _conversaciones = [];
    private readonly Dictionary<Guid, Guid> _pedidos = [];
    private readonly List<MensajeOfertaChat> _mensajes = [];
    private readonly OperadorNegociacion _operador;
    private PublicacionParaOferta _publicacion;

    public OfertasTests()
    {
        _publicacion = Publicacion();

        _repositoryMock.Setup(r => r.ObtenerPublicacionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => id == _publicacion.Id ? _publicacion : null);
        _repositoryMock.Setup(r => r.ObtenerConversacionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => _conversaciones.FirstOrDefault(c => c.Id == id));
        _repositoryMock.Setup(r => r.AbrirConversacionAsync(It.IsAny<Conversacion>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Conversacion nueva, CancellationToken _) =>
            {
                var existente = _conversaciones.FirstOrDefault(c => c.PublicacionId == nueva.PublicacionId && c.CompradorId == nueva.CompradorId);
                if (existente is not null)
                    return existente;
                _conversaciones.Add(nueva);
                return nueva;
            });
        _repositoryMock.Setup(r => r.ListarDeConversacionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => _ofertas.Where(o => o.ConversacionId == id).OrderBy(o => o.CreadaEn).ToList());
        _repositoryMock.Setup(r => r.ObtenerConversacionIdDeOfertaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => _ofertas.FirstOrDefault(o => o.Id == id)?.ConversacionId);
        _repositoryMock.Setup(r => r.Agregar(It.IsAny<Oferta>())).Callback<Oferta>(_ofertas.Add);
        _repositoryMock.Setup(r => r.ObtenerPedidosDeOfertasAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> ids, CancellationToken _) =>
                _pedidos.Where(p => ids.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value));

        _chatMock.Setup(c => c.PublicarAsync(It.IsAny<MensajeOfertaChat>(), It.IsAny<CancellationToken>()))
            .Callback<MensajeOfertaChat, CancellationToken>((m, _) => _mensajes.Add(m))
            .Returns(Task.CompletedTask);
        _crearPedidoMock
            .Setup(c => c.EjecutarDesdeOfertaAsync(It.IsAny<Guid>(), It.IsAny<CrearPedidoRequest>(), It.IsAny<OfertaAceptada>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, CrearPedidoRequest, OfertaAceptada, CancellationToken>((_, _, oferta, _) => _pedidos[oferta.OfertaId] = Guid.NewGuid())
            .ReturnsAsync((PedidoCreadoResponse)null!);
        _unitOfWorkMock
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((operacion, ct) => operacion(ct));

        _operador = new OperadorNegociacion(_repositoryMock.Object, _chatMock.Object, _tiempo, NullLogger<OperadorNegociacion>.Instance);
        ComoUsuario(CompradorId);
    }

    private static PublicacionParaOferta Publicacion(
        string estado = EstadosPublicacion.Activa,
        string modalidad = ModalidadesPublicacion.Venta,
        string[]? metodos = null,
        string[]? entregas = null) =>
        new(Guid.Parse("07200000-0000-0000-0000-0000000000b1"), VendedorId, "Charizard", "https://img/charizard.jpg", 1000m,
            estado, modalidad, false,
            metodos ?? [MetodosPagoPublicacion.Transferencia, MetodosPagoPublicacion.Efectivo],
            entregas ?? [TiposEntregaPublicacion.EnPersona, TiposEntregaPublicacion.Encomienda]);

    private void ComoUsuario(Guid usuarioId) =>
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);

    private CrearOferta Crear() =>
        new(new CrearOfertaRequestValidator(), new MontoOfertaRequestValidator(), _repositoryMock.Object, _operador,
            _currentUserMock.Object, _unitOfWorkMock.Object, _tiempo);

    private Contraofertar Contraofertar() =>
        new(new MontoOfertaRequestValidator(), _repositoryMock.Object, _operador, _currentUserMock.Object, _unitOfWorkMock.Object, _tiempo);

    private AceptarOferta Aceptar() =>
        new(_operador, _crearPedidoMock.Object, _currentUserMock.Object, _unitOfWorkMock.Object, _tiempo);

    private RechazarOferta Rechazar() =>
        new(_operador, _currentUserMock.Object, _unitOfWorkMock.Object, _tiempo);

    private Task<OfertaDto> OfertarComoCompradorAsync(decimal monto = 700m)
    {
        ComoUsuario(CompradorId);
        return Crear().EjecutarAsync(new CrearOfertaRequest(_publicacion.Id, monto));
    }

    private void VerificarPedidoCreado(Times veces) =>
        _crearPedidoMock.Verify(c => c.EjecutarDesdeOfertaAsync(
            It.IsAny<Guid>(), It.IsAny<CrearPedidoRequest>(), It.IsAny<OfertaAceptada>(), It.IsAny<CancellationToken>()), veces);

    // ---------- Crear ----------

    [Fact]
    public async Task Crear_MontoValido_AbreConversacionGuardaOfertaYPublicaEnChat()
    {
        // Act
        var oferta = await OfertarComoCompradorAsync(700m);

        // Assert
        _conversaciones.Should().ContainSingle(c => c.CompradorId == CompradorId && c.VendedorId == VendedorId);
        _ofertas.Should().ContainSingle(o => o.Monto == 700m && o.Estado == EstadosOferta.Pendiente);
        oferta.Estado.Should().Be(EstadosOferta.Pendiente);
        oferta.MontoActual.Should().Be(700m);
        oferta.PrecioPublicado.Should().Be(1000m);
        oferta.VenceEn.Should().Be(Ahora.AddHours(48));
        oferta.ConversacionId.Should().Be(_conversaciones[0].Id);
        oferta.Rondas.Should().ContainSingle(r => r.AutorId == CompradorId && r.Monto == 700m);
        oferta.Publicacion.Titulo.Should().Be("Charizard");
        oferta.PedidoId.Should().BeNull();
        _mensajes.Should().ContainSingle(m => m.Texto == "Ofreció L 700.00" && m.OfertaId == oferta.Id && m.AutorId == CompradorId);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Crear_MontoCero_LanzaValidationExceptionSinGuardar()
    {
        // Act
        var accion = () => OfertarComoCompradorAsync(0m);

        // Assert
        await accion.Should().ThrowAsync<ValidationException>();
        _ofertas.Should().BeEmpty();
    }

    [Theory]
    [InlineData(499.99, "La oferta mínima es L 500.00.")]
    [InlineData(1000, "La oferta debe ser menor que el precio publicado (L 1,000.00).")]
    public async Task Crear_MontoFueraDeRango_LanzaValidationExceptionEnMonto(decimal monto, string mensaje)
    {
        // Act
        var accion = () => OfertarComoCompradorAsync(monto);

        // Assert
        (await accion.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.PropertyName == "Monto" && e.ErrorMessage == mensaje);
    }

    [Fact]
    public async Task Crear_VendedorEnSuAnuncio_LanzaForbidden()
    {
        // Arrange
        ComoUsuario(VendedorId);

        // Act
        var accion = () => Crear().EjecutarAsync(new CrearOfertaRequest(_publicacion.Id, 700m));

        // Assert
        await accion.Should().ThrowAsync<ForbiddenException>();
    }

    [Theory]
    [InlineData(EstadosPublicacion.EnNegociacion, ModalidadesPublicacion.Venta)]
    [InlineData(EstadosPublicacion.Activa, ModalidadesPublicacion.Trade)]
    public async Task Crear_PublicacionQueNoAceptaOfertas_LanzaPublicacionNoActiva(string estado, string modalidad)
    {
        // Arrange
        _publicacion = Publicacion(estado, modalidad);

        // Act
        var accion = () => OfertarComoCompradorAsync();

        // Assert
        (await accion.Should().ThrowAsync<ConflictoEstadoException>())
            .Which.Codigo.Should().Be(NegociacionOferta.CodigoPublicacionNoActiva);
    }

    [Fact]
    public async Task Crear_PublicacionInexistente_LanzaNotFound()
    {
        // Act
        var accion = () => Crear().EjecutarAsync(new CrearOfertaRequest(Guid.NewGuid(), 700m));

        // Assert
        await accion.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Crear_ConOfertaAbierta_LanzaOfertaActivaExistenteConConversacionId()
    {
        // Arrange
        var primera = await OfertarComoCompradorAsync(700m);

        // Act
        var accion = () => OfertarComoCompradorAsync(750m);

        // Assert
        var error = (await accion.Should().ThrowAsync<ConflictoEstadoException>()).Which;
        error.Codigo.Should().Be(NegociacionOferta.CodigoOfertaActivaExistente);
        error.Datos["conversacionId"].Should().Be(primera.ConversacionId);
        _ofertas.Should().HaveCount(1);
    }

    [Fact]
    public async Task Crear_ConOfertaAbiertaYaVencida_LaVenceYCreaOtraEnLaMismaConversacion()
    {
        // Arrange
        var primera = await OfertarComoCompradorAsync(700m);
        _tiempo.Advance(TimeSpan.FromHours(49));

        // Act
        var segunda = await OfertarComoCompradorAsync(750m);

        // Assert
        _ofertas.Single(o => o.Id == primera.Id).Estado.Should().Be(EstadosOferta.Vencida);
        segunda.ConversacionId.Should().Be(primera.ConversacionId);
        segunda.Estado.Should().Be(EstadosOferta.Pendiente);
        _mensajes.Should().Contain(m => m.Texto == TextosOfertaChat.Vencio && m.AutorId == VendedorId);
    }

    [Fact]
    public async Task CrearEnConversacion_NoParticipante_LanzaForbidden()
    {
        // Arrange
        var primera = await OfertarComoCompradorAsync();
        ComoUsuario(OtroId);

        // Act
        var accion = () => Crear().EjecutarEnConversacionAsync(primera.ConversacionId, new MontoOfertaRequest(700m));

        // Assert
        await accion.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task CrearEnConversacion_TrasRechazo_CreaNuevaNegociacion()
    {
        // Arrange
        var primera = await OfertarComoCompradorAsync(600m);
        ComoUsuario(VendedorId);
        await Rechazar().EjecutarAsync(primera.Id);
        ComoUsuario(CompradorId);

        // Act
        var segunda = await Crear().EjecutarEnConversacionAsync(primera.ConversacionId, new MontoOfertaRequest(800m));

        // Assert
        segunda.Id.Should().NotBe(primera.Id);
        segunda.Rondas.Should().ContainSingle();
        _ofertas.Should().HaveCount(2);
    }

    // ---------- Flujo completo ----------

    [Fact]
    public async Task Flujo_OfertaContraofertaYAceptacion_CreaPedidoConPrecioAcordado()
    {
        // Arrange
        var inicial = await OfertarComoCompradorAsync(700m);

        // Act: el vendedor contraoferta y el comprador acepta.
        ComoUsuario(VendedorId);
        var contra = await Contraofertar().EjecutarAsync(inicial.Id, new MontoOfertaRequest(900m));
        ComoUsuario(CompradorId);
        var aceptada = await Aceptar().EjecutarAsync(contra.Id);

        // Assert
        contra.Id.Should().NotBe(inicial.Id);
        contra.Estado.Should().Be(EstadosOferta.Contraofertada);
        contra.Rondas.Select(r => r.Monto).Should().Equal(700m, 900m);
        _ofertas.Single(o => o.Id == inicial.Id).Estado.Should().Be(EstadosOferta.Contraofertada);
        _ofertas.Single(o => o.Id == contra.Id).OfertaPadreId.Should().Be(inicial.Id);

        aceptada.Estado.Should().Be(EstadosOferta.Aceptada);
        aceptada.MontoActual.Should().Be(900m);
        aceptada.VenceEn.Should().BeNull();
        aceptada.PedidoId.Should().Be(_pedidos[contra.Id]);
        _crearPedidoMock.Verify(c => c.EjecutarDesdeOfertaAsync(
            CompradorId,
            It.Is<CrearPedidoRequest>(r => r.PublicacionId == _publicacion.Id
                && r.MetodoPago == MetodosPagoPublicacion.Transferencia
                && r.TipoEntrega == TiposEntregaPublicacion.Encomienda),
            new OfertaAceptada(contra.Id, 900m),
            It.IsAny<CancellationToken>()), Times.Once);
        _mensajes.Select(m => m.Texto).Should().Equal("Ofreció L 700.00", "Contraofertó L 900.00", "Aceptó la oferta de L 900.00");
    }

    [Fact]
    public async Task Aceptar_DosVeces_DevuelveElMismoPedidoSinCrearOtro()
    {
        // Arrange
        var oferta = await OfertarComoCompradorAsync(800m);
        ComoUsuario(VendedorId);
        var primera = await Aceptar().EjecutarAsync(oferta.Id);

        // Act
        var segunda = await Aceptar().EjecutarAsync(oferta.Id);

        // Assert
        segunda.Estado.Should().Be(EstadosOferta.Aceptada);
        segunda.PedidoId.Should().Be(primera.PedidoId).And.NotBeNull();
        VerificarPedidoCreado(Times.Once());
        _mensajes.Count(m => m.Texto.StartsWith("Aceptó")).Should().Be(1);
    }

    [Fact]
    public async Task Aceptar_SoloEfectivo_UsaEntregaEnPersonaConPuntoPorAcordar()
    {
        // Arrange
        _publicacion = Publicacion(metodos: [MetodosPagoPublicacion.Efectivo]);
        var oferta = await OfertarComoCompradorAsync(800m);
        ComoUsuario(VendedorId);

        // Act
        await Aceptar().EjecutarAsync(oferta.Id);

        // Assert
        _crearPedidoMock.Verify(c => c.EjecutarDesdeOfertaAsync(
            CompradorId,
            It.Is<CrearPedidoRequest>(r => r.MetodoPago == MetodosPagoPublicacion.Efectivo
                && r.TipoEntrega == TiposEntregaPublicacion.EnPersona
                && r.PuntoEncuentro == AceptarOferta.PuntoEncuentroPorAcordar),
            It.IsAny<OfertaAceptada>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Aceptar_AutorDeLaOferta_LanzaNoEsSuTurno()
    {
        // Arrange
        var oferta = await OfertarComoCompradorAsync();

        // Act
        var accion = () => Aceptar().EjecutarAsync(oferta.Id);

        // Assert
        (await accion.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(NegociacionOferta.CodigoNoEsSuTurno);
        VerificarPedidoCreado(Times.Never());
    }

    [Fact]
    public async Task Aceptar_NoParticipante_LanzaForbidden()
    {
        // Arrange
        var oferta = await OfertarComoCompradorAsync();
        ComoUsuario(OtroId);

        // Act
        var accion = () => Aceptar().EjecutarAsync(oferta.Id);

        // Assert
        await accion.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Aceptar_OfertaInexistente_LanzaNotFound()
    {
        // Arrange
        ComoUsuario(VendedorId);

        // Act
        var accion = () => Aceptar().EjecutarAsync(Guid.NewGuid());

        // Assert
        await accion.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Aceptar_Pasadas48Horas_LaMarcaVencidaYLanzaOfertaVencida()
    {
        // Arrange
        var oferta = await OfertarComoCompradorAsync();
        _tiempo.Advance(TimeSpan.FromHours(48));
        ComoUsuario(VendedorId);

        // Act
        var accion = () => Aceptar().EjecutarAsync(oferta.Id);

        // Assert
        (await accion.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(NegociacionOferta.CodigoOfertaVencida);
        _ofertas.Single().Estado.Should().Be(EstadosOferta.Vencida);
        VerificarPedidoCreado(Times.Never());
        _mensajes.Should().Contain(m => m.Texto == TextosOfertaChat.Vencio);
    }

    [Fact]
    public async Task Aceptar_PublicacionYaReservada_LanzaPublicacionNoActivaSinCrearPedido()
    {
        // Arrange
        var oferta = await OfertarComoCompradorAsync();
        _publicacion = Publicacion(EstadosPublicacion.EnNegociacion);
        ComoUsuario(VendedorId);

        // Act
        var accion = () => Aceptar().EjecutarAsync(oferta.Id);

        // Assert
        (await accion.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(NegociacionOferta.CodigoPublicacionNoActiva);
        VerificarPedidoCreado(Times.Never());
    }

    // ---------- Contraofertar ----------

    [Fact]
    public async Task Contraofertar_OfertaYaContraofertada_LanzaOfertaResuelta()
    {
        // Arrange
        var inicial = await OfertarComoCompradorAsync(700m);
        ComoUsuario(VendedorId);
        await Contraofertar().EjecutarAsync(inicial.Id, new MontoOfertaRequest(900m));
        ComoUsuario(CompradorId);

        // Act: responder a la oferta anterior, que ya fue cerrada.
        var accion = () => Contraofertar().EjecutarAsync(inicial.Id, new MontoOfertaRequest(800m));

        // Assert
        (await accion.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(NegociacionOferta.CodigoOfertaResuelta);
    }

    [Fact]
    public async Task Contraofertar_MontoFueraDelRango_LanzaValidationExceptionEnMonto()
    {
        // Arrange
        var inicial = await OfertarComoCompradorAsync(700m);
        ComoUsuario(VendedorId);

        // Act
        var accion = () => Contraofertar().EjecutarAsync(inicial.Id, new MontoOfertaRequest(650m));

        // Assert
        (await accion.Should().ThrowAsync<ValidationException>()).Which.Errors.Should().ContainSingle(e => e.PropertyName == "Monto");
        _ofertas.Should().ContainSingle().Which.Estado.Should().Be(EstadosOferta.Pendiente);
    }

    [Fact]
    public async Task Contraofertar_MontoCero_LanzaValidationException()
    {
        // Act
        var accion = () => Contraofertar().EjecutarAsync(Guid.NewGuid(), new MontoOfertaRequest(0m));

        // Assert
        await accion.Should().ThrowAsync<ValidationException>();
    }

    // ---------- Rechazar ----------

    [Fact]
    public async Task Rechazar_Vendedor_QuedaRechazadaYPublicaEnChat()
    {
        // Arrange
        var oferta = await OfertarComoCompradorAsync();
        ComoUsuario(VendedorId);

        // Act
        var rechazada = await Rechazar().EjecutarAsync(oferta.Id);

        // Assert
        rechazada.Estado.Should().Be(EstadosOferta.Rechazada);
        rechazada.VenceEn.Should().BeNull();
        _mensajes.Should().Contain(m => m.Texto == "Rechazó la oferta" && m.AutorId == VendedorId);
    }

    [Fact]
    public async Task Rechazar_OfertaYaRechazada_LanzaOfertaResuelta()
    {
        // Arrange
        var oferta = await OfertarComoCompradorAsync();
        ComoUsuario(VendedorId);
        await Rechazar().EjecutarAsync(oferta.Id);

        // Act
        var accion = () => Rechazar().EjecutarAsync(oferta.Id);

        // Assert
        (await accion.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(NegociacionOferta.CodigoOfertaResuelta);
    }

    [Fact]
    public async Task Rechazar_FallaElChat_IgualDevuelveLaOfertaRechazada()
    {
        // Arrange
        var oferta = await OfertarComoCompradorAsync();
        _chatMock.Setup(c => c.PublicarAsync(It.IsAny<MensajeOfertaChat>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("hub caído"));
        ComoUsuario(VendedorId);

        // Act
        var rechazada = await Rechazar().EjecutarAsync(oferta.Id);

        // Assert
        rechazada.Estado.Should().Be(EstadosOferta.Rechazada);
    }

    // ---------- Consultas ----------

    [Fact]
    public async Task Obtener_NoParticipante_LanzaForbidden()
    {
        // Arrange
        var oferta = await OfertarComoCompradorAsync();
        ComoUsuario(OtroId);

        // Act
        var accion = () => new ObtenerOferta(_operador, _currentUserMock.Object).EjecutarAsync(oferta.Id);

        // Assert
        await accion.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Obtener_PorIdDeOfertaAnterior_DevuelveLaNegociacionConLaOfertaVigente()
    {
        // Arrange
        var inicial = await OfertarComoCompradorAsync(700m);
        ComoUsuario(VendedorId);
        var contra = await Contraofertar().EjecutarAsync(inicial.Id, new MontoOfertaRequest(900m));

        // Act
        var oferta = await new ObtenerOferta(_operador, _currentUserMock.Object).EjecutarAsync(inicial.Id);

        // Assert
        oferta.Id.Should().Be(contra.Id);
        oferta.Rondas.Should().HaveCount(2);
    }

    [Fact]
    public async Task ListarDeConversacion_DevuelveNegociacionesDeLaMasAntiguaALaMasReciente()
    {
        // Arrange
        var primera = await OfertarComoCompradorAsync(600m);
        ComoUsuario(VendedorId);
        await Rechazar().EjecutarAsync(primera.Id);
        _tiempo.Advance(TimeSpan.FromMinutes(10));
        var segunda = await OfertarComoCompradorAsync(800m);

        // Act
        var lista = await new ListarOfertasConversacion(_repositoryMock.Object, _operador, _currentUserMock.Object)
            .EjecutarAsync(primera.ConversacionId);

        // Assert
        lista.Select(o => o.Id).Should().Equal(primera.Id, segunda.Id);
        lista.Select(o => o.Estado).Should().Equal(EstadosOferta.Rechazada, EstadosOferta.Pendiente);
    }

    [Fact]
    public async Task ListarDeConversacion_ConversacionInexistente_LanzaNotFound()
    {
        // Act
        var accion = () => new ListarOfertasConversacion(_repositoryMock.Object, _operador, _currentUserMock.Object)
            .EjecutarAsync(Guid.NewGuid());

        // Assert
        await accion.Should().ThrowAsync<NotFoundException>();
    }

    // ---------- Vencimiento automático ----------

    [Fact]
    public async Task Vencer_OfertasSinRespuesta_LasMarcaVencidasYPublicaANombreDeQuienDebiaResponder()
    {
        // Arrange
        await OfertarComoCompradorAsync();
        _tiempo.Advance(TimeSpan.FromHours(50));
        _repositoryMock.Setup(r => r.ListarPendientesAntesDeAsync(Ahora.AddHours(2), VencerOfertas.MaximoPorVuelta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _ofertas.Where(o => o.EstaPendiente).ToList());
        _mensajes.Clear();

        // Act
        var vencidas = await new VencerOfertas(_repositoryMock.Object, _operador, _unitOfWorkMock.Object, _tiempo).EjecutarAsync();

        // Assert
        vencidas.Should().Be(1);
        _ofertas.Single().Estado.Should().Be(EstadosOferta.Vencida);
        _mensajes.Should().ContainSingle(m => m.Texto == TextosOfertaChat.Vencio && m.AutorId == VendedorId);
    }

    [Fact]
    public async Task Vencer_SinPendientes_NoGuarda()
    {
        // Arrange
        _repositoryMock.Setup(r => r.ListarPendientesAntesDeAsync(It.IsAny<DateTimeOffset>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        // Act
        var vencidas = await new VencerOfertas(_repositoryMock.Object, _operador, _unitOfWorkMock.Object, _tiempo).EjecutarAsync();

        // Assert
        vencidas.Should().Be(0);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
