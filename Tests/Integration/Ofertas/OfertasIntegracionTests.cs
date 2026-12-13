using Application.Common.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Application.Features.Ofertas.Services;
using Application.Features.Ofertas.Validators;
using Application.Features.Pedidos.Services;
using Application.Features.Pedidos.Validators;
using Core.Constants;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Integration.Ofertas;

/// <summary>
/// HU-07.2 contra Postgres real: oferta → contraoferta → aceptación crea el pedido al precio acordado (con el
/// CrearPedido de HU-05.1), de dos ofertas simultáneas del mismo comprador solo una se guarda, y el vencimiento
/// toma solo las pendientes de hace 48 h o más.
/// </summary>
public class OfertasIntegracionTests : IClassFixture<OfertasIntegracionTests.DatosOfertasFixture>
{
    private static readonly Guid Vendedor = Usuario(1);
    private static readonly Guid CompradorA = Usuario(2);
    private static readonly Guid CompradorB = Usuario(3);
    private static readonly Guid PublicacionFlujo = Publicacion(1);
    private static readonly Guid PublicacionDoble = Publicacion(2);
    private static readonly Guid PublicacionVencida = Publicacion(3);
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly DatosOfertasFixture _fixture;

    public OfertasIntegracionTests(DatosOfertasFixture fixture)
    {
        _fixture = fixture;
    }

    private static Guid Usuario(int n) => Guid.Parse($"07200000-0000-0000-0000-{n:D12}");
    private static Guid Publicacion(int n) => Guid.Parse($"07200000-0000-0000-0000-0000000000b{n}");

    private static ICurrentUserService Como(Guid usuarioId)
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);
        return currentUser.Object;
    }

    private static OperadorNegociacion Operador(OfertaRepository repo, TimeProvider tiempo) =>
        new(repo, Mock.Of<IPublicadorChatOfertas>(), tiempo, NullLogger<OperadorNegociacion>.Instance);

    private async Task<OfertaDto> OfertarAsync(Guid compradorId, Guid publicacionId, decimal monto)
    {
        await using var db = _fixture.CrearDbContext();
        var repo = new OfertaRepository(db);
        var tiempo = new FakeTimeProvider(Ahora);
        var useCase = new CrearOferta(new CrearOfertaRequestValidator(), new MontoOfertaRequestValidator(), repo,
            Operador(repo, tiempo), Como(compradorId), db, tiempo);
        return await useCase.EjecutarAsync(new CrearOfertaRequest(publicacionId, monto));
    }

    [Fact]
    public async Task Flujo_OfertaContraofertaYAceptacion_CreaPedidoConPrecioAcordado()
    {
        // Arrange
        var tiempo = new FakeTimeProvider(Ahora);
        var inicial = await OfertarAsync(CompradorA, PublicacionFlujo, 1000m);

        OfertaDto contra;
        await using (var db = _fixture.CrearDbContext())
        {
            var repo = new OfertaRepository(db);
            contra = await new Contraofertar(new MontoOfertaRequestValidator(), repo, Operador(repo, tiempo), Como(Vendedor), db, tiempo)
                .EjecutarAsync(inicial.Id, new MontoOfertaRequest(1200m));
        }

        // Act
        OfertaDto aceptada;
        await using (var db = _fixture.CrearDbContext())
        {
            var repo = new OfertaRepository(db);
            var crearPedido = new CrearPedido(new CrearPedidoRequestValidator(), new PedidoWriteRepository(db), Como(CompradorA), db, tiempo);
            aceptada = await new AceptarOferta(Operador(repo, tiempo), crearPedido, Como(CompradorA), db, tiempo).EjecutarAsync(contra.Id);
        }

        // Assert
        aceptada.Estado.Should().Be(EstadosOferta.Aceptada);
        aceptada.PedidoId.Should().NotBeNull();
        await using var lectura = _fixture.CrearDbContext();
        var pedido = await lectura.Pedidos.AsNoTracking().SingleAsync(p => p.Id == aceptada.PedidoId);
        pedido.Precio.Should().Be(1200m);
        pedido.OfertaId.Should().Be(contra.Id);
        pedido.CompradorId.Should().Be(CompradorA);
        (await lectura.Ofertas.AsNoTracking().SingleAsync(o => o.Id == inicial.Id)).Estado.Should().Be(EstadosOferta.Contraofertada);
        (await lectura.Publicaciones.AsNoTracking().SingleAsync(p => p.Id == PublicacionFlujo)).Estado
            .Should().Be(EstadosPublicacion.EnNegociacion);
    }

    [Fact]
    public async Task Crear_DosOfertasSimultaneasDelMismoComprador_SoloUnaSeGuarda()
    {
        // Act
        var intentos = new[] { OfertarAsync(CompradorB, PublicacionDoble, 900m), OfertarAsync(CompradorB, PublicacionDoble, 950m) };
        var resultados = await Task.WhenAll(intentos.Select(async intento =>
        {
            try { await intento; return (Exception?)null; }
            catch (Exception ex) { return ex; }
        }));

        // Assert
        resultados.Count(r => r is null).Should().Be(1);
        resultados.Should().ContainSingle(r => r is ConflictoEstadoException
            && ((ConflictoEstadoException)r!).Codigo == NegociacionOferta.CodigoOfertaActivaExistente);
        await using var db = _fixture.CrearDbContext();
        (await db.Conversaciones.CountAsync(c => c.PublicacionId == PublicacionDoble)).Should().Be(1);
        (await db.Ofertas.CountAsync(o => db.Conversaciones.Any(c => c.Id == o.ConversacionId && c.PublicacionId == PublicacionDoble)))
            .Should().Be(1);
    }

    [Fact]
    public async Task Vencer_SoloLasPendientesDeHace48HorasOMas()
    {
        // Arrange
        var tiempo = new FakeTimeProvider(Ahora);

        // Act
        int vencidas;
        await using (var db = _fixture.CrearDbContext())
        {
            var repo = new OfertaRepository(db);
            vencidas = await new VencerOfertas(repo, Operador(repo, tiempo), db, tiempo).EjecutarAsync();
        }

        // Assert
        vencidas.Should().Be(1);
        await using var lectura = _fixture.CrearDbContext();
        (await lectura.Ofertas.AsNoTracking().SingleAsync(o => o.Id == DatosOfertasFixture.OfertaVieja)).Estado.Should().Be(EstadosOferta.Vencida);
        (await lectura.Ofertas.AsNoTracking().SingleAsync(o => o.Id == DatosOfertasFixture.OfertaReciente)).Estado.Should().Be(EstadosOferta.Pendiente);
    }

    public class DatosOfertasFixture : PostgresFixture
    {
        public static readonly Guid OfertaVieja = Guid.Parse("07200000-0000-0000-0000-0000000000d1");
        public static readonly Guid OfertaReciente = Guid.Parse("07200000-0000-0000-0000-0000000000d2");

        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync("""
                INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email) VALUES
                    ('07200000-0000-0000-0000-000000000001', 'vendedor072', 'Tegucigalpa', 'v072@cz.hn', 'V072@CZ.HN'),
                    ('07200000-0000-0000-0000-000000000002', 'compradora072', 'Tegucigalpa', 'a072@cz.hn', 'A072@CZ.HN'),
                    ('07200000-0000-0000-0000-000000000003', 'compradorb072', 'Tegucigalpa', 'b072@cz.hn', 'B072@CZ.HN');

                INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                         precio, modalidad, metodos_pago, tipo_entrega, costo_envio, ciudad)
                SELECT p.id::uuid, '07200000-0000-0000-0000-000000000001', c.id, g.tipo, p.titulo, g.codigo, 1500,
                       'Venta', ARRAY['Transferencia', 'Efectivo'], ARRAY['EnPersona', 'Encomienda'], 120, 'Tegucigalpa'
                FROM (VALUES ('07200000-0000-0000-0000-0000000000b1', 'Charizard'),
                             ('07200000-0000-0000-0000-0000000000b2', 'Black Lotus'),
                             ('07200000-0000-0000-0000-0000000000b3', 'Pikachu')) AS p(id, titulo)
                CROSS JOIN LATERAL (SELECT id FROM categoria LIMIT 1) c
                CROSS JOIN LATERAL (SELECT tipo, codigo FROM guia_condicion WHERE tipo = 'Carta' LIMIT 1) g;

                INSERT INTO conversacion (id, publicacion_id, comprador_id, vendedor_id, creado_en) VALUES
                    ('07200000-0000-0000-0000-0000000000c3', '07200000-0000-0000-0000-0000000000b3',
                     '07200000-0000-0000-0000-000000000002', '07200000-0000-0000-0000-000000000001', '2026-12-01T00:00:00Z');

                INSERT INTO oferta (id, conversacion_id, autor_id, monto, estado, creada_en) VALUES
                    ('07200000-0000-0000-0000-0000000000d1', '07200000-0000-0000-0000-0000000000c3',
                     '07200000-0000-0000-0000-000000000002', 900, 'Pendiente', '2026-12-10T14:00:00Z'),
                    ('07200000-0000-0000-0000-0000000000d2', '07200000-0000-0000-0000-0000000000c3',
                     '07200000-0000-0000-0000-000000000002', 950, 'Pendiente', '2026-12-11T15:00:00Z');
                """);
        }
    }
}
