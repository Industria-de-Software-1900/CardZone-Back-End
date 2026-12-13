using Application.Features.Pedidos.Services;
using Core.Constants;
using FluentAssertions;
using Infrastructure.Identity;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace CardZone.Tests.Integration.Pedidos;

/// <summary>
/// HU-05.2 contra Postgres real: el cierre automático toma solo los pedidos enviados hace 7 días o más
/// (según el historial), deja la publicación Vendida y actualiza las ventas completadas del vendedor.
/// </summary>
public class EstadosPedidoIntegracionTests : IClassFixture<EstadosPedidoIntegracionTests.DatosEstadosFixture>
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Vendedor = Guid.Parse("05200000-0000-0000-0000-000000000001");
    private static readonly Guid PedidoViejo = Guid.Parse("05200000-0000-0000-0000-0000000000c1");
    private static readonly Guid PedidoReciente = Guid.Parse("05200000-0000-0000-0000-0000000000c2");
    private static readonly Guid PublicacionVieja = Guid.Parse("05200000-0000-0000-0000-0000000000b1");

    private readonly DatosEstadosFixture _fixture;

    public EstadosPedidoIntegracionTests(DatosEstadosFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task CompletarSinConfirmar_SoloLosEnviadosHace7DiasOMas()
    {
        // Arrange
        var tiempo = new FakeTimeProvider(Ahora);

        // Act
        int completados;
        await using (var db = _fixture.CrearDbContext())
        {
            var repo = new PedidoWriteRepository(db);
            var completador = new CompletadorPedido(repo, new ResumenCalificacionesService(db), db, tiempo);
            completados = await new CompletarPedidosSinConfirmar(repo, completador, tiempo,
                NullLogger<CompletarPedidosSinConfirmar>.Instance).EjecutarAsync();
        }

        // Assert
        completados.Should().Be(1);
        await using var lectura = _fixture.CrearDbContext();
        (await lectura.Pedidos.AsNoTracking().SingleAsync(p => p.Id == PedidoViejo)).Estado.Should().Be(EstadosPedido.Completado);
        (await lectura.Pedidos.AsNoTracking().SingleAsync(p => p.Id == PedidoReciente)).Estado.Should().Be(EstadosPedido.Enviado);
        (await lectura.Publicaciones.AsNoTracking().SingleAsync(p => p.Id == PublicacionVieja)).Estado.Should().Be(EstadosPublicacion.Vendida);
        (await lectura.Users.AsNoTracking().SingleAsync(u => u.Id == Vendedor)).VentasCompletadas.Should().Be(1);
        (await lectura.HistorialEstadosPedido.AsNoTracking().CountAsync(h => h.PedidoId == PedidoViejo && h.UsuarioId == null))
            .Should().Be(2);
    }

    public class DatosEstadosFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync("""
                INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email) VALUES
                    ('05200000-0000-0000-0000-000000000001', 'vendedor052', 'Tegucigalpa', 'v052@cz.hn', 'V052@CZ.HN'),
                    ('05200000-0000-0000-0000-000000000002', 'comprador052', 'Tegucigalpa', 'c052@cz.hn', 'C052@CZ.HN');

                INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                         precio, modalidad, metodos_pago, tipo_entrega, ciudad, estado)
                SELECT p.id::uuid, '05200000-0000-0000-0000-000000000001', c.id, g.tipo, p.titulo, g.codigo, 1000,
                       'Venta', ARRAY['Transferencia'], ARRAY['Encomienda'], 'Tegucigalpa', 'EnNegociacion'
                FROM (VALUES ('05200000-0000-0000-0000-0000000000b1', 'Enviado hace 8 días'),
                             ('05200000-0000-0000-0000-0000000000b2', 'Enviado hace 2 días')) AS p(id, titulo)
                CROSS JOIN LATERAL (SELECT id FROM categoria LIMIT 1) c
                CROSS JOIN LATERAL (SELECT tipo, codigo FROM guia_condicion WHERE tipo = 'Carta' LIMIT 1) g;

                INSERT INTO pedido (id, publicacion_id, comprador_id, vendedor_id, precio, metodo_pago, tipo_entrega,
                                    estado, numero_guia) VALUES
                    ('05200000-0000-0000-0000-0000000000c1', '05200000-0000-0000-0000-0000000000b1',
                     '05200000-0000-0000-0000-000000000002', '05200000-0000-0000-0000-000000000001', 1000,
                     'Transferencia', 'Encomienda', 'Enviado', 'GU-1'),
                    ('05200000-0000-0000-0000-0000000000c2', '05200000-0000-0000-0000-0000000000b2',
                     '05200000-0000-0000-0000-000000000002', '05200000-0000-0000-0000-000000000001', 1000,
                     'Transferencia', 'Encomienda', 'Enviado', 'GU-2');

                INSERT INTO historial_estado_pedido (pedido_id, estado_anterior, estado_nuevo, usuario_id, fecha) VALUES
                    ('05200000-0000-0000-0000-0000000000c1', 'Pagado', 'Enviado', '05200000-0000-0000-0000-000000000001', '2026-12-12T12:00:00Z'),
                    ('05200000-0000-0000-0000-0000000000c2', 'Pagado', 'Enviado', '05200000-0000-0000-0000-000000000001', '2026-12-18T12:00:00Z');
                """);
        }
    }
}
