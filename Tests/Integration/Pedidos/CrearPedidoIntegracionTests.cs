using Application.Common.Interfaces;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Services;
using Application.Features.Pedidos.Validators;
using Core.Constants;
using Core.Exceptions;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Integration.Pedidos;

/// <summary>
/// HU-05.1 contra Postgres real: el pedido se guarda con su total generado e historial, y de dos compras
/// simultáneas de la misma publicación solo una gana (la otra recibe ConflictoEstadoException → 409).
/// </summary>
public class CrearPedidoIntegracionTests : IClassFixture<CrearPedidoIntegracionTests.DatosPedidosFixture>
{
    private static readonly Guid Vendedor = Usuario(1);
    private static readonly Guid CompradorA = Usuario(2);
    private static readonly Guid CompradorB = Usuario(3);
    private static readonly Guid PublicacionSimple = Publicacion(1);
    private static readonly Guid PublicacionDisputada = Publicacion(2);
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly DatosPedidosFixture _fixture;

    public CrearPedidoIntegracionTests(DatosPedidosFixture fixture)
    {
        _fixture = fixture;
    }

    private static Guid Usuario(int n) => Guid.Parse($"05100000-0000-0000-0000-{n:D12}");
    private static Guid Publicacion(int n) => Guid.Parse($"05100000-0000-0000-0000-0000000000b{n}");

    private async Task<PedidoCreadoResponse> ComprarAsync(Guid compradorId, Guid publicacionId)
    {
        await using var db = _fixture.CrearDbContext();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(compradorId);
        var useCase = new CrearPedido(new CrearPedidoRequestValidator(), new PedidoWriteRepository(db),
            currentUser.Object, db, new FakeTimeProvider(Ahora));
        return await useCase.EjecutarAsync(new CrearPedidoRequest(
            publicacionId, MetodosPagoPublicacion.Transferencia, TiposEntregaPublicacion.Encomienda, null));
    }

    [Fact]
    public async Task Crear_GuardaPedidoConTotalHistorialYReserva()
    {
        // Act
        var respuesta = await ComprarAsync(CompradorA, PublicacionSimple);

        // Assert
        await using var db = _fixture.CrearDbContext();
        var pedido = await db.Pedidos.AsNoTracking().SingleAsync(p => p.Id == respuesta.Id);
        pedido.Total.Should().Be(1620m, "la columna generada debe coincidir con el total calculado en el back");
        respuesta.Total.Should().Be(pedido.Total);
        (await db.Publicaciones.AsNoTracking().SingleAsync(p => p.Id == PublicacionSimple)).Estado
            .Should().Be(EstadosPublicacion.EnNegociacion);
        (await db.HistorialEstadosPedido.AsNoTracking().CountAsync(h => h.PedidoId == respuesta.Id)).Should().Be(1);
    }

    [Fact]
    public async Task Crear_DosComprasSimultaneas_UnaGanaYLaOtraRecibeConflicto()
    {
        // Act
        var compras = new[] { ComprarAsync(CompradorA, PublicacionDisputada), ComprarAsync(CompradorB, PublicacionDisputada) };
        var resultados = await Task.WhenAll(compras.Select(async compra =>
        {
            try { await compra; return (Exception?)null; }
            catch (Exception ex) { return ex; }
        }));

        // Assert
        resultados.Count(r => r is null).Should().Be(1);
        resultados.Should().ContainSingle(r => r is ConflictoEstadoException);
        await using var db = _fixture.CrearDbContext();
        (await db.Pedidos.CountAsync(p => p.PublicacionId == PublicacionDisputada)).Should().Be(1);
    }

    public class DatosPedidosFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync("""
                INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email) VALUES
                    ('05100000-0000-0000-0000-000000000001', 'vendedor051', 'Tegucigalpa', 'v051@cz.hn', 'V051@CZ.HN'),
                    ('05100000-0000-0000-0000-000000000002', 'compradora051', 'Tegucigalpa', 'a051@cz.hn', 'A051@CZ.HN'),
                    ('05100000-0000-0000-0000-000000000003', 'compradorb051', 'Tegucigalpa', 'b051@cz.hn', 'B051@CZ.HN');

                INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                         precio, modalidad, metodos_pago, tipo_entrega, costo_envio, ciudad)
                SELECT p.id::uuid, '05100000-0000-0000-0000-000000000001', c.id, g.tipo, p.titulo, g.codigo, 1500,
                       'Venta', ARRAY['Transferencia', 'Efectivo'], ARRAY['EnPersona', 'Encomienda'], 120, 'Tegucigalpa'
                FROM (VALUES ('05100000-0000-0000-0000-0000000000b1', 'Charizard'),
                             ('05100000-0000-0000-0000-0000000000b2', 'Black Lotus')) AS p(id, titulo)
                CROSS JOIN LATERAL (SELECT id FROM categoria LIMIT 1) c
                CROSS JOIN LATERAL (SELECT tipo, codigo FROM guia_condicion WHERE tipo = 'Carta' LIMIT 1) g;
                """);
        }
    }
}
