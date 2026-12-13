using Application.Common.Interfaces;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Notificaciones.Manejadores;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Application.Features.Ofertas.Services;
using Application.Features.Ofertas.Validators;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using Application.Features.Publicaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Events;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Ofertas;

/// <summary>HU-07.2: reglas de montos (R3, R4, R7), turnos y vencimiento (R6, R8, R9) y casos de uso con mocks.</summary>
public class OfertasTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid Comprador = Guid.NewGuid();
    private static readonly Guid Vendedor = Guid.NewGuid();
    private static readonly Guid ConversacionId = Guid.NewGuid();

    // ---------- MontosOferta ----------

    [Theory]
    [InlineData(1000, 500)]
    [InlineData(999.99, 500)]
    [InlineData(0.03, 0.02)]
    public void Minimo_RedondeaHaciaArribaAlCentavo(decimal precio, decimal esperado) =>
        MontosOferta.Minimo(precio).Should().Be(esperado);

    [Theory]
    [InlineData(499.99, true)]  // R3: menos del 50 %
    [InlineData(500, false)]
    [InlineData(999.99, false)]
    [InlineData(1000, true)]    // R4: igual al precio
    [InlineData(1200, true)]
    public void ValidarOferta_RespetaMinimoYPrecio(decimal monto, bool hayError) =>
        (MontosOferta.ValidarOferta(monto, 1000m) is not null).Should().Be(hayError);

    [Theory]
    [InlineData(600, true)]   // igual al último del comprador
    [InlineData(600.01, false)]
    [InlineData(799.99, false)]
    [InlineData(800, true)]   // igual al último del vendedor
    public void ValidarContraoferta_EstrictamenteEntreAmbosMontos(decimal monto, bool hayError) =>
        (MontosOferta.ValidarContraoferta(monto, 1000m, 600m, 800m) is not null).Should().Be(hayError);

    [Fact]
    public void Lempiras_FormateaConSeparadorDeMiles() =>
        MontosOferta.Lempiras(1234.5m).Should().Be("L 1,234.50");

    // ---------- NegociacionOferta ----------

    private static (Oferta Raiz, Oferta Contra) Cadena()
    {
        var raiz = Oferta.Crear(ConversacionId, Comprador, 600m, null, Ahora);
        raiz.MarcarContraofertada(Ahora.AddHours(1));
        var contra = Oferta.Crear(ConversacionId, Vendedor, 800m, raiz.Id, Ahora.AddHours(1));
        return (raiz, contra);
    }

    [Fact]
    public void Armar_EncadenaRondasPorPadre()
    {
        var (raiz, contra) = Cadena();
        var otra = Oferta.Crear(ConversacionId, Comprador, 550m, null, Ahora.AddHours(5));

        var negociaciones = NegociacionOferta.Armar([contra, otra, raiz], Comprador, Vendedor);

        negociaciones.Should().HaveCount(2);
        negociaciones[0].Rondas.Should().Equal(raiz, contra);
        negociaciones[1].Rondas.Should().Equal(otra);
    }

    [Fact]
    public void EstadoVisible_SegunAutorDeLaUltimaRondaYPlazo()
    {
        var raiz = Oferta.Crear(ConversacionId, Comprador, 600m, null, Ahora);
        NegociacionOferta.Armar([raiz], Comprador, Vendedor)[0].EstadoVisible(Ahora)
            .Should().Be(EstadosOferta.Pendiente);

        var (r, contra) = Cadena();
        var negociacion = NegociacionOferta.Armar([r, contra], Comprador, Vendedor)[0];
        negociacion.EstadoVisible(Ahora.AddHours(2)).Should().Be(EstadosOferta.Contraofertada);
        negociacion.VenceEn.Should().Be(Ahora.AddHours(49));
        negociacion.EstadoVisible(Ahora.AddHours(49)).Should().Be(EstadosOferta.Vencida);
        negociacion.EstaAbierta(Ahora.AddHours(49)).Should().BeFalse();
    }

    [Fact]
    public void ValidarTurno_QuienEnvioElUltimoMontoNoResponde()
    {
        var (raiz, contra) = Cadena();
        var negociacion = NegociacionOferta.Armar([raiz, contra], Comprador, Vendedor)[0];

        var act = () => negociacion.ValidarTurno(Vendedor);

        act.Should().Throw<ConflictoEstadoException>().Which.Codigo.Should().Be(CodigosOferta.NoEsSuTurno);
        negociacion.Invoking(n => n.ValidarTurno(Comprador)).Should().NotThrow();
    }

    [Theory]
    [InlineData(EstadosOferta.Aceptada, CodigosOferta.OfertaResuelta)]
    [InlineData(EstadosOferta.Rechazada, CodigosOferta.OfertaResuelta)]
    [InlineData(EstadosOferta.Vencida, CodigosOferta.OfertaVencida)]
    public void ValidarTurno_OfertaCerrada_Conflicto(string estado, string codigo)
    {
        var raiz = Oferta.Crear(ConversacionId, Comprador, 600m, null, Ahora);
        if (estado == EstadosOferta.Aceptada) raiz.Aceptar(Ahora);
        if (estado == EstadosOferta.Rechazada) raiz.Rechazar(Ahora);
        if (estado == EstadosOferta.Vencida) raiz.Vencer(Ahora);

        var act = () => NegociacionOferta.Armar([raiz], Comprador, Vendedor)[0].ValidarTurno(Vendedor);

        act.Should().Throw<ConflictoEstadoException>().Which.Codigo.Should().Be(codigo);
    }

    // ---------- CrearOferta ----------

    private static Publicacion Publicacion(string modalidad = ModalidadesPublicacion.Venta, decimal? precio = 1000m) => new()
    {
        Id = Guid.NewGuid(),
        VendedorId = Vendedor,
        Titulo = "Charizard",
        Precio = precio,
        Modalidad = modalidad,
        Estado = EstadosPublicacion.Activa
    };

    private sealed class EscenarioCrear
    {
        public Mock<IPublicacionWriteRepository> Publicaciones { get; } = new();
        public Mock<IAbrirConversacion> Abrir { get; } = new();
        public Mock<IOfertaRepository> Ofertas { get; } = new();
        public Mock<IOfertasReadRepository> Lectura { get; } = new();
        public Mock<IMensajesSistemaOferta> Mensajes { get; } = new();
        public Mock<IPublicadorEventos> Eventos { get; } = new();
        public Mock<IUnitOfWork> UnitOfWork { get; } = new();
        public List<Oferta> Filas { get; } = [];
        public Conversacion Conversacion { get; }

        public EscenarioCrear(Publicacion publicacion)
        {
            Conversacion = Conversacion.Crear(publicacion.Id, Comprador, Vendedor, Ahora);
            Publicaciones.Setup(p => p.ObtenerConDetalleAsync(publicacion.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(publicacion);
            Abrir.Setup(a => a.EjecutarAsync(It.IsAny<AbrirConversacionRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AbrirConversacionResultado(Conversacion.Id, false));
            Ofertas.Setup(o => o.BloquearConversacionAsync(Conversacion.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Conversacion);
            Ofertas.Setup(o => o.ListarPorConversacionAsync(Conversacion.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => Filas.ToList());
            Ofertas.Setup(o => o.Agregar(It.IsAny<Oferta>())).Callback<Oferta>(Filas.Add);
            Mensajes.Setup(m => m.Agregar(It.IsAny<Conversacion>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<DateTimeOffset>()))
                .Returns((Conversacion c, Guid a, string t, DateTimeOffset h) => Mensaje.CrearTexto(c.Id, a, t, h));
            Lectura.Setup(l => l.ObtenerContextoAsync(Conversacion.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new ContextoOfertas(Conversacion.Id, publicacion.Id, Comprador, Vendedor,
                    publicacion.Titulo, null, publicacion.Precio, Filas.ToList(), new Dictionary<Guid, Guid>()));
            UnitOfWork.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
                .Returns((Func<CancellationToken, Task> op, CancellationToken ct) => op(ct));
        }

        public CrearOferta CasoDeUso(Guid usuarioId, DateTimeOffset? ahora = null)
        {
            var currentUser = new Mock<ICurrentUserService>();
            currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);
            return new CrearOferta(new CrearOfertaRequestValidator(), Publicaciones.Object, Abrir.Object, Ofertas.Object,
                Lectura.Object, Mensajes.Object, Eventos.Object, currentUser.Object, UnitOfWork.Object,
                new FakeTimeProvider(ahora ?? Ahora));
        }
    }

    [Fact]
    public async Task CrearOferta_Valida_GuardaRondaPendienteMensajeYEvento()
    {
        var publicacion = Publicacion();
        var e = new EscenarioCrear(publicacion);

        var dto = await e.CasoDeUso(Comprador).EjecutarAsync(new CrearOfertaRequest(publicacion.Id, 750m));

        dto.Estado.Should().Be(EstadosOferta.Pendiente);
        dto.MontoActual.Should().Be(750m);
        dto.PrecioPublicado.Should().Be(1000m);
        dto.VenceEn.Should().Be(Ahora.AddHours(48));
        e.Mensajes.Verify(m => m.Agregar(e.Conversacion, Comprador, "Ofreció L 750.00", Ahora), Times.Once);
        e.Mensajes.Verify(m => m.DifundirAsync(e.Conversacion, It.IsAny<Mensaje>(), dto.Id), Times.Once);
        e.UnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        e.Eventos.Verify(ev => ev.PublicarAsync(
            It.Is<OfertaActualizada>(o => o.Accion == OfertaActualizada.Ofrecida && o.DestinatarioId == Vendedor),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CrearOferta_EnSuPropioAnuncio_Forbidden()
    {
        var publicacion = Publicacion();
        var e = new EscenarioCrear(publicacion);

        var act = () => e.CasoDeUso(Vendedor).EjecutarAsync(new CrearOfertaRequest(publicacion.Id, 750m));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task CrearOferta_PublicacionTrade_ConflictoPublicacionNoActiva()
    {
        var publicacion = Publicacion(ModalidadesPublicacion.Trade, null);
        var e = new EscenarioCrear(publicacion);

        var act = () => e.CasoDeUso(Comprador).EjecutarAsync(new CrearOfertaRequest(publicacion.Id, 750m));

        (await act.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(CodigosOferta.PublicacionNoActiva);
    }

    [Theory]
    [InlineData(499.99)]
    [InlineData(1000)]
    public async Task CrearOferta_MontoFueraDeRango_ErrorDeValidacionEnMonto(decimal monto)
    {
        var publicacion = Publicacion();
        var e = new EscenarioCrear(publicacion);

        var act = () => e.CasoDeUso(Comprador).EjecutarAsync(new CrearOfertaRequest(publicacion.Id, monto));

        (await act.Should().ThrowAsync<ValidationException>()).Which.Errors.Should().ContainSingle(f => f.PropertyName == "Monto");
        e.UnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CrearOferta_ConOtraAbierta_ConflictoConConversacionId()
    {
        var publicacion = Publicacion();
        var e = new EscenarioCrear(publicacion);
        e.Filas.Add(Oferta.Crear(e.Conversacion.Id, Comprador, 600m, null, Ahora.AddHours(-1)));

        var act = () => e.CasoDeUso(Comprador).EjecutarAsync(new CrearOfertaRequest(publicacion.Id, 750m));

        var ex = (await act.Should().ThrowAsync<ConflictoEstadoException>()).Which;
        ex.Codigo.Should().Be(CodigosOferta.OfertaActivaExistente);
        ex.Datos["conversacionId"].Should().Be(e.Conversacion.Id);
    }

    [Fact]
    public async Task CrearOferta_LaAnteriorVencio_LaCierraYCreaOtra()
    {
        var publicacion = Publicacion();
        var e = new EscenarioCrear(publicacion);
        var vieja = Oferta.Crear(e.Conversacion.Id, Comprador, 600m, null, Ahora.AddHours(-49));
        e.Filas.Add(vieja);

        var dto = await e.CasoDeUso(Comprador).EjecutarAsync(new CrearOfertaRequest(publicacion.Id, 700m));

        vieja.Estado.Should().Be(EstadosOferta.Vencida);
        dto.Id.Should().NotBe(vieja.Id);
        dto.Estado.Should().Be(EstadosOferta.Pendiente);
        e.Mensajes.Verify(m => m.Agregar(e.Conversacion, Vendedor, GestorNegociacion.TextoVencida, Ahora), Times.Once);
    }

    // ---------- Responder (GestorNegociacion + acciones) ----------

    private sealed class EscenarioResponder
    {
        public EscenarioCrear Base { get; }
        public Publicacion Publicacion { get; } = Publicacion();

        public EscenarioResponder()
        {
            Base = new EscenarioCrear(Publicacion);
            Base.Lectura.Setup(l => l.ObtenerConversacionDeOfertaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid id, CancellationToken _) =>
                    Base.Filas.Any(f => f.Id == id) ? Base.Conversacion.Id : null);
            Base.Publicaciones.Setup(p => p.ObtenerConDetalleAsync(Base.Conversacion.PublicacionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Publicacion);
        }

        public Oferta Ofrecer(decimal monto, DateTimeOffset? cuando = null)
        {
            var oferta = Oferta.Crear(Base.Conversacion.Id, Comprador, monto, null, cuando ?? Ahora);
            Base.Filas.Add(oferta);
            return oferta;
        }

        public GestorNegociacion Gestor(Guid usuarioId, DateTimeOffset? ahora = null)
        {
            var currentUser = new Mock<ICurrentUserService>();
            currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);
            return new GestorNegociacion(Base.Ofertas.Object, Base.Lectura.Object, Base.Publicaciones.Object,
                Base.Mensajes.Object, Base.Eventos.Object, currentUser.Object, Base.UnitOfWork.Object,
                new FakeTimeProvider(ahora ?? Ahora.AddHours(1)));
        }
    }

    [Fact]
    public async Task Aceptar_VendedorEnSuTurno_QuedaAceptadaYEsIdempotente()
    {
        var e = new EscenarioResponder();
        var oferta = e.Ofrecer(750m);
        var aceptar = new AceptarOferta(e.Gestor(Vendedor));

        var dto = await aceptar.EjecutarAsync(oferta.Id);
        var otraVez = await aceptar.EjecutarAsync(oferta.Id);

        dto.Estado.Should().Be(EstadosOferta.Aceptada);
        otraVez.Estado.Should().Be(EstadosOferta.Aceptada);
        oferta.RespondidaEn.Should().Be(Ahora.AddHours(1));
        e.Base.Mensajes.Verify(m => m.Agregar(It.IsAny<Conversacion>(), Vendedor, "Aceptó la oferta de L 750.00",
            It.IsAny<DateTimeOffset>()), Times.Once);
        e.Base.Eventos.Verify(ev => ev.PublicarAsync(It.IsAny<OfertaActualizada>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Aceptar_ElMismoAutor_NoEsSuTurno()
    {
        var e = new EscenarioResponder();
        var oferta = e.Ofrecer(750m);

        var act = () => new AceptarOferta(e.Gestor(Comprador)).EjecutarAsync(oferta.Id);

        (await act.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(CodigosOferta.NoEsSuTurno);
    }

    [Fact]
    public async Task Responder_UnTercero_Forbidden()
    {
        var e = new EscenarioResponder();
        var oferta = e.Ofrecer(750m);

        var act = () => new RechazarOferta(e.Gestor(Guid.NewGuid())).EjecutarAsync(oferta.Id);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Responder_PasadasLas48Horas_GuardaVencidaYDevuelveConflicto()
    {
        var e = new EscenarioResponder();
        var oferta = e.Ofrecer(750m);

        var act = () => new AceptarOferta(e.Gestor(Vendedor, Ahora.AddHours(48))).EjecutarAsync(oferta.Id);

        (await act.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(CodigosOferta.OfertaVencida);
        oferta.Estado.Should().Be(EstadosOferta.Vencida);
        e.Base.UnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        e.Base.Mensajes.Verify(m => m.Agregar(It.IsAny<Conversacion>(), Vendedor, GestorNegociacion.TextoVencida,
            It.IsAny<DateTimeOffset>()), Times.Once);
    }

    [Fact]
    public async Task Contraofertar_EntreMontos_EncadenaNuevaRondaYCambiaElTurno()
    {
        var e = new EscenarioResponder();
        var oferta = e.Ofrecer(600m);

        var dto = await new ContraofertarOferta(e.Gestor(Vendedor), new ContraofertarRequestValidator())
            .EjecutarAsync(oferta.Id, new ContraofertarRequest(800m));

        oferta.Estado.Should().Be(EstadosOferta.Contraofertada);
        dto.Estado.Should().Be(EstadosOferta.Contraofertada);
        dto.Rondas.Select(r => (r.AutorId, r.Monto)).Should().Equal((Comprador, 600m), (Vendedor, 800m));
        e.Base.Filas[^1].OfertaPadreId.Should().Be(oferta.Id);

        var act = () => new AceptarOferta(e.Gestor(Vendedor)).EjecutarAsync(oferta.Id);
        (await act.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(CodigosOferta.NoEsSuTurno);
    }

    [Theory]
    [InlineData(600)]   // igual a la del comprador
    [InlineData(1000)]  // igual al precio (el vendedor aún no contraofertó)
    public async Task Contraofertar_FueraDelRango_ErrorEnMonto(decimal monto)
    {
        var e = new EscenarioResponder();
        var oferta = e.Ofrecer(600m);

        var act = () => new ContraofertarOferta(e.Gestor(Vendedor), new ContraofertarRequestValidator())
            .EjecutarAsync(oferta.Id, new ContraofertarRequest(monto));

        (await act.Should().ThrowAsync<ValidationException>()).Which.Errors.Should().ContainSingle(f => f.PropertyName == "Monto");
        oferta.Estado.Should().Be(EstadosOferta.Pendiente);
    }

    [Fact]
    public async Task Rechazar_EnSuTurno_QuedaRechazada()
    {
        var e = new EscenarioResponder();
        var oferta = e.Ofrecer(600m);

        var dto = await new RechazarOferta(e.Gestor(Vendedor)).EjecutarAsync(oferta.Id);

        dto.Estado.Should().Be(EstadosOferta.Rechazada);
        dto.VenceEn.Should().BeNull();
    }

    // ---------- PagarOferta ----------

    private static (PagarOferta CasoDeUso, Mock<ICrearPedido> CrearPedido) Pagar(
        Guid usuarioId, Oferta oferta, Dictionary<Guid, Guid>? pedidos = null)
    {
        var lectura = new Mock<IOfertasReadRepository>();
        lectura.Setup(l => l.ObtenerConversacionDeOfertaAsync(oferta.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ConversacionId);
        lectura.Setup(l => l.ObtenerContextoAsync(ConversacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContextoOfertas(ConversacionId, Guid.NewGuid(), Comprador, Vendedor, "Charizard", null, 1000m,
                [oferta], pedidos ?? []));
        var crearPedido = new Mock<ICrearPedido>();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);
        return (new PagarOferta(lectura.Object, crearPedido.Object, currentUser.Object, new FakeTimeProvider(Ahora)), crearPedido);
    }

    private static readonly PagarOfertaRequest SolicitudPago =
        new(MetodosPagoPublicacion.Transferencia, TiposEntregaPublicacion.Encomienda, null);

    [Fact]
    public async Task Pagar_OfertaAceptada_CreaPedidoAlMontoAcordado()
    {
        var oferta = Oferta.Crear(ConversacionId, Comprador, 750m, null, Ahora);
        oferta.Aceptar(Ahora);
        var (pagar, crearPedido) = Pagar(Comprador, oferta);

        await pagar.EjecutarAsync(oferta.Id, SolicitudPago);

        crearPedido.Verify(c => c.EjecutarDesdeOfertaAsync(Comprador,
            It.Is<CrearPedidoRequest>(r => r.MetodoPago == MetodosPagoPublicacion.Transferencia),
            new OfertaAceptada(oferta.Id, 750m), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Pagar_OfertaPendiente_ConflictoNoAceptada()
    {
        var oferta = Oferta.Crear(ConversacionId, Comprador, 750m, null, Ahora);

        var act = () => Pagar(Comprador, oferta).CasoDeUso.EjecutarAsync(oferta.Id, SolicitudPago);

        (await act.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(CodigosOferta.OfertaNoAceptada);
    }

    [Fact]
    public async Task Pagar_ConPedidoExistente_ConflictoConPedidoId()
    {
        var oferta = Oferta.Crear(ConversacionId, Comprador, 750m, null, Ahora);
        oferta.Aceptar(Ahora);
        var pedidoId = Guid.NewGuid();

        var act = () => Pagar(Comprador, oferta, new() { [oferta.Id] = pedidoId }).CasoDeUso.EjecutarAsync(oferta.Id, SolicitudPago);

        var ex = (await act.Should().ThrowAsync<ConflictoEstadoException>()).Which;
        ex.Codigo.Should().Be(CodigosOferta.PedidoExistente);
        ex.Datos["pedidoId"].Should().Be(pedidoId);
    }

    [Fact]
    public async Task Pagar_ElVendedor_Forbidden()
    {
        var oferta = Oferta.Crear(ConversacionId, Comprador, 750m, null, Ahora);
        oferta.Aceptar(Ahora);

        var act = () => Pagar(Vendedor, oferta).CasoDeUso.EjecutarAsync(oferta.Id, SolicitudPago);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    // ---------- Notificación ----------

    [Theory]
    [InlineData(OfertaActualizada.Ofrecida, TiposNotificacion.OfertaRecibida)]
    [InlineData(OfertaActualizada.Contraofertada, TiposNotificacion.OfertaRecibida)]
    [InlineData(OfertaActualizada.Aceptada, TiposNotificacion.OfertaAceptada)]
    [InlineData(OfertaActualizada.Rechazada, TiposNotificacion.OfertaAceptada)]
    public async Task Notificar_UsaElTipoYEnlazaAlChat(string accion, string tipo)
    {
        var notificaciones = new Mock<INotificacionService>();
        var evento = new OfertaActualizada(Guid.NewGuid(), ConversacionId, Comprador, Vendedor, accion, 750m, Ahora);

        await new NotificarOfertaActualizada(notificaciones.Object).ManejarAsync(evento);

        notificaciones.Verify(n => n.NotificarAsync(
            It.Is<SolicitudNotificacion>(s => s.UsuarioId == Vendedor && s.Tipo == tipo
                && s.Enlace == EnlacesNotificacion.Conversacion(ConversacionId)),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
