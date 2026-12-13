using Application.Common.Interfaces;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Services;
using Application.Features.Ofertas.Validators;
using Application.Features.Pedidos.Services;
using Application.Features.Pedidos.Validators;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Core.Exceptions;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Integration.Ofertas;

/// <summary>
/// HU-07.2 contra Postgres real: rondas encadenadas por oferta_padre_id, mensajes de sistema, vencimiento perezoso,
/// respuestas simultáneas serializadas por FOR UPDATE, pedido con oferta_id y conteo del panel del vendedor.
/// Cada prueba usa su propia publicación y conversación (n).
/// </summary>
public class OfertasIntegracionTests : IClassFixture<OfertasIntegracionTests.DatosFixture>
{
    private static Guid U(int n) => Guid.Parse($"07200000-0000-0000-0000-{n:D12}");
    private static Guid P(int n) => Guid.Parse($"07200000-0000-0000-0000-0000000001{n:D2}");
    private static Guid C(int n) => Guid.Parse($"07200000-0000-0000-0000-0000000002{n:D2}");
    private static readonly Guid Vendedor = U(1);
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly DatosFixture _fixture;

    public OfertasIntegracionTests(DatosFixture fixture)
    {
        _fixture = fixture;
    }

    private static Guid Comprador(int n) => U(n + 1);

    private static ICurrentUserService Usuario(Guid id)
    {
        var mock = new Mock<ICurrentUserService>();
        mock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(id);
        return mock.Object;
    }

    private static MensajesSistemaOferta Mensajes(AppDbContext db) =>
        new(new MensajeRepository(db), Mock.Of<IDifusorMensajesChat>(), NullLogger<MensajesSistemaOferta>.Instance);

    private async Task<OfertaDto> OfrecerAsync(int n, decimal monto, DateTimeOffset? ahora = null)
    {
        await using var db = _fixture.CrearDbContext();
        var abrir = new Mock<IAbrirConversacion>();
        abrir.Setup(a => a.EjecutarAsync(It.IsAny<AbrirConversacionRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AbrirConversacionResultado(C(n), false));
        return await new CrearOferta(new CrearOfertaRequestValidator(), new PublicacionWriteRepository(db), abrir.Object,
                new OfertaRepository(db), new OfertasReadRepository(db), Mensajes(db), Mock.Of<IPublicadorEventos>(),
                Usuario(Comprador(n)), db, new FakeTimeProvider(ahora ?? Ahora))
            .EjecutarAsync(new CrearOfertaRequest(P(n), monto));
    }

    private async Task<T> ResponderAsync<T>(Guid usuarioId, DateTimeOffset ahora,
        Func<GestorNegociacion, Task<T>> accion)
    {
        await using var db = _fixture.CrearDbContext();
        var gestor = new GestorNegociacion(new OfertaRepository(db), new OfertasReadRepository(db),
            new PublicacionWriteRepository(db), Mensajes(db), Mock.Of<IPublicadorEventos>(), Usuario(usuarioId), db,
            new FakeTimeProvider(ahora));
        return await accion(gestor);
    }

    private Task<OfertaDto> AceptarAsync(Guid usuarioId, Guid ofertaId, DateTimeOffset ahora) =>
        ResponderAsync(usuarioId, ahora, g => new AceptarOferta(g).EjecutarAsync(ofertaId));

    private Task<OfertaDto> ContraofertarAsync(Guid usuarioId, Guid ofertaId, decimal monto, DateTimeOffset ahora) =>
        ResponderAsync(usuarioId, ahora, g => new ContraofertarOferta(g, new ContraofertarRequestValidator())
            .EjecutarAsync(ofertaId, new ContraofertarRequest(monto)));

    private async Task<List<string?>> TextosAsync(int n)
    {
        await using var db = _fixture.CrearDbContext();
        return await db.Mensajes.AsNoTracking().Where(m => m.ConversacionId == C(n))
            .OrderBy(m => m.EnviadoEn).Select(m => m.Texto).ToListAsync();
    }

    [Fact]
    public async Task Negociacion_OfertaContraofertaAceptarYPagar_PedidoConOfertaIdYMontoAcordado()
    {
        const int n = 1;
        var oferta = await OfrecerAsync(n, 600m);
        await ContraofertarAsync(Vendedor, oferta.Id, 850m, Ahora.AddHours(1));
        var contra = await ContraofertarAsync(Comprador(n), oferta.Id, 700m, Ahora.AddHours(2));
        var aceptada = await AceptarAsync(Vendedor, oferta.Id, Ahora.AddHours(3));

        contra.Estado.Should().Be(EstadosOferta.Pendiente);
        aceptada.Estado.Should().Be(EstadosOferta.Aceptada);
        aceptada.Rondas.Select(r => r.Monto).Should().Equal(600m, 850m, 700m);
        aceptada.PedidoId.Should().BeNull();

        await using (var db = _fixture.CrearDbContext())
        {
            var filas = await db.Ofertas.AsNoTracking().Where(o => o.ConversacionId == C(n)).OrderBy(o => o.CreadaEn).ToListAsync();
            filas.Select(f => f.Estado).Should().Equal(
                EstadosOferta.Contraofertada, EstadosOferta.Contraofertada, EstadosOferta.Aceptada);
            filas[1].OfertaPadreId.Should().Be(filas[0].Id);
            filas[2].OfertaPadreId.Should().Be(filas[1].Id);
        }

        (await TextosAsync(n)).Should().Equal(
            "Ofreció L 600.00", "Contraofertó L 850.00", "Contraofertó L 700.00", "Aceptó la oferta de L 700.00");

        await using (var db = _fixture.CrearDbContext())
        {
            var pagar = new PagarOferta(new OfertasReadRepository(db),
                new CrearPedido(new CrearPedidoRequestValidator(), new PedidoWriteRepository(db), Usuario(Comprador(n)), db,
                    new FakeTimeProvider(Ahora.AddHours(4))),
                Usuario(Comprador(n)), new FakeTimeProvider(Ahora.AddHours(4)));
            var pedido = await pagar.EjecutarAsync(oferta.Id,
                new PagarOfertaRequest(MetodosPagoPublicacion.Transferencia, TiposEntregaPublicacion.EnPersona, "Mall"));

            var guardado = await db.Pedidos.AsNoTracking().SingleAsync(p => p.Id == pedido.Id);
            var ultimaRonda = await db.Ofertas.AsNoTracking()
                .SingleAsync(o => o.ConversacionId == C(n) && o.Estado == EstadosOferta.Aceptada);
            guardado.OfertaId.Should().Be(ultimaRonda.Id);
            guardado.Precio.Should().Be(700m);
        }

        await using var lectura = _fixture.CrearDbContext();
        var final = await new ObtenerOferta(new OfertasReadRepository(lectura), Usuario(Vendedor),
            new FakeTimeProvider(Ahora.AddHours(5))).EjecutarAsync(oferta.Id);
        final.PedidoId.Should().NotBeNull();
    }

    [Fact]
    public async Task Crear_ConOtraAbierta_ConflictoYSinNuevaFila()
    {
        const int n = 2;
        await OfrecerAsync(n, 600m);

        var act = () => OfrecerAsync(n, 650m, Ahora.AddHours(1));

        (await act.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(CodigosOferta.OfertaActivaExistente);
        await using var db = _fixture.CrearDbContext();
        (await db.Ofertas.CountAsync(o => o.ConversacionId == C(n))).Should().Be(1);
    }

    [Fact]
    public async Task Responder_Pasadas48Horas_QuedaVencidaYSePuedeOfertarDeNuevo()
    {
        const int n = 3;
        var oferta = await OfrecerAsync(n, 600m);

        var act = () => AceptarAsync(Vendedor, oferta.Id, Ahora.AddHours(49));

        (await act.Should().ThrowAsync<ConflictoEstadoException>()).Which.Codigo.Should().Be(CodigosOferta.OfertaVencida);
        await using (var db = _fixture.CrearDbContext())
            (await db.Ofertas.AsNoTracking().SingleAsync(o => o.Id == oferta.Id)).Estado.Should().Be(EstadosOferta.Vencida);
        (await TextosAsync(n)).Should().EndWith(GestorNegociacion.TextoVencida);

        var nueva = await OfrecerAsync(n, 650m, Ahora.AddHours(50));
        nueva.Id.Should().NotBe(oferta.Id);

        await using var lectura = _fixture.CrearDbContext();
        var lista = await new ListarOfertasConversacion(new OfertasReadRepository(lectura), Usuario(Comprador(n)),
            new FakeTimeProvider(Ahora.AddHours(50))).EjecutarAsync(C(n));
        lista.Select(o => o.Estado).Should().Equal(EstadosOferta.Vencida, EstadosOferta.Pendiente);
    }

    [Fact]
    public async Task Responder_AceptarYContraofertarALaVez_SoloUnaGana()
    {
        const int n = 4;
        var oferta = await OfrecerAsync(n, 600m);

        var acciones = new[]
        {
            AceptarAsync(Vendedor, oferta.Id, Ahora.AddHours(1)),
            ContraofertarAsync(Vendedor, oferta.Id, 800m, Ahora.AddHours(1))
        };
        var resultados = await Task.WhenAll(acciones.Select(async a =>
        {
            try { await a; return (Exception?)null; }
            catch (Exception ex) { return ex; }
        }));

        resultados.Count(r => r is null).Should().Be(1);
        resultados.Should().ContainSingle(r => r is ConflictoEstadoException);
        await using var db = _fixture.CrearDbContext();
        var filas = await db.Ofertas.AsNoTracking().Where(o => o.ConversacionId == C(n)).ToListAsync();
        filas.Count(f => f.Estado == EstadosOferta.Pendiente || f.Estado == EstadosOferta.Aceptada).Should().Be(1);
    }

    [Fact]
    public async Task ResumenVendedor_NoCuentaOfertasVencidas()
    {
        const int n = 5;
        await OfrecerAsync(n, 600m);

        async Task<int> ContarAsync(DateTimeOffset ahora)
        {
            await using var db = _fixture.CrearDbContext();
            var totales = await new ResumenVendedorReadRepository(db, new FakeTimeProvider(ahora))
                .ObtenerTotalesAsync(Vendedor, Ahora.AddDays(-30), Ahora.AddDays(30));
            return totales.OfertasSinResponder;
        }

        var antes = await ContarAsync(Ahora.AddHours(47));
        var despues = await ContarAsync(Ahora.AddHours(49));

        (antes - despues).Should().Be(1);
    }

    public class DatosFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync("""
                INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email)
                SELECT ('07200000-0000-0000-0000-' || lpad(i::text, 12, '0'))::uuid, 'usuario' || i, 'Tegucigalpa',
                       'u' || i || '@cz.hn', 'U' || i || '@CZ.HN'
                FROM generate_series(1, 6) AS i;

                INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                         precio, modalidad, metodos_pago, tipo_entrega, costo_envio, ciudad, estado)
                SELECT ('07200000-0000-0000-0000-0000000001' || lpad(i::text, 2, '0'))::uuid,
                       '07200000-0000-0000-0000-000000000001', c.id, 'Carta', 'Carta ' || i, 'LP',
                       1000.00, 'Venta', ARRAY['Transferencia', 'Efectivo'], ARRAY['EnPersona', 'Encomienda'], 0,
                       'Tegucigalpa', 'Activa'
                FROM generate_series(1, 5) AS i
                JOIN categoria c ON c.codigo = 'cartas-tcg';

                INSERT INTO conversacion (id, publicacion_id, comprador_id, vendedor_id)
                SELECT ('07200000-0000-0000-0000-0000000002' || lpad(i::text, 2, '0'))::uuid,
                       ('07200000-0000-0000-0000-0000000001' || lpad(i::text, 2, '0'))::uuid,
                       ('07200000-0000-0000-0000-' || lpad((i + 1)::text, 12, '0'))::uuid,
                       '07200000-0000-0000-0000-000000000001'
                FROM generate_series(1, 5) AS i;
                """);
        }
    }
}
