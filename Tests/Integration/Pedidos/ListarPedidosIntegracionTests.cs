using Core.Constants;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;

namespace CardZone.Tests.Integration.Pedidos;

/// <summary>
/// HU-05.3 contra Postgres real: compras y ventas del usuario, más recientes primero, con foto de portada,
/// título y la otra parte; nunca pedidos ajenos.
/// </summary>
public class ListarPedidosIntegracionTests : IClassFixture<ListarPedidosIntegracionTests.DatosListadoFixture>
{
    private static readonly Guid Ana = Guid.Parse("05300000-0000-0000-0000-000000000001");
    private static readonly Guid Beto = Guid.Parse("05300000-0000-0000-0000-000000000002");
    private static readonly Guid PedidoViejo = Guid.Parse("05300000-0000-0000-0000-0000000000c1");
    private static readonly Guid PedidoNuevo = Guid.Parse("05300000-0000-0000-0000-0000000000c2");

    private readonly DatosListadoFixture _fixture;

    public ListarPedidosIntegracionTests(DatosListadoFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Listar_ComoComprador_MasRecientesPrimeroConFotoYVendedor()
    {
        // Arrange
        await using var db = _fixture.CrearDbContext();

        // Act
        var compras = await new HistorialPedidosReadRepository(db).ListarAsync(Beto, false, null, 1, 20);

        // Assert
        compras.Total.Should().Be(2);
        compras.Items.Select(p => p.Id).Should().Equal(PedidoNuevo, PedidoViejo);
        compras.Items[0].FotoUrl.Should().Be("https://cdn/portada.png");
        compras.Items[0].Titulo.Should().Be("Pikachu");
        compras.Items[0].Total.Should().Be(1120m);
        compras.Items[0].Contraparte.NombreUsuario.Should().Be("ana053");
    }

    [Fact]
    public async Task Listar_ComoVendedorFiltrandoEstado_SoloSusVentasDeEseEstado()
    {
        // Arrange
        await using var db = _fixture.CrearDbContext();
        var repo = new HistorialPedidosReadRepository(db);

        // Act
        var ventasPagadas = await repo.ListarAsync(Ana, true, EstadosPedido.Pagado, 1, 20);
        var comprasDeAna = await repo.ListarAsync(Ana, false, null, 1, 20);

        // Assert
        ventasPagadas.Items.Should().ContainSingle().Which.Id.Should().Be(PedidoViejo);
        ventasPagadas.Items[0].Contraparte.NombreUsuario.Should().Be("beto053");
        comprasDeAna.Total.Should().Be(0);
    }

    public class DatosListadoFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync("""
                INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email) VALUES
                    ('05300000-0000-0000-0000-000000000001', 'ana053', 'Tegucigalpa', 'a053@cz.hn', 'A053@CZ.HN'),
                    ('05300000-0000-0000-0000-000000000002', 'beto053', 'Tegucigalpa', 'b053@cz.hn', 'B053@CZ.HN');

                INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                         precio, modalidad, ciudad, estado)
                SELECT p.id::uuid, '05300000-0000-0000-0000-000000000001', c.id, g.tipo, p.titulo, g.codigo, 1000,
                       'Venta', 'Tegucigalpa', 'EnNegociacion'
                FROM (VALUES ('05300000-0000-0000-0000-0000000000b1', 'Charizard'),
                             ('05300000-0000-0000-0000-0000000000b2', 'Pikachu')) AS p(id, titulo)
                CROSS JOIN LATERAL (SELECT id FROM categoria LIMIT 1) c
                CROSS JOIN LATERAL (SELECT tipo, codigo FROM guia_condicion WHERE tipo = 'Carta' LIMIT 1) g;

                INSERT INTO foto_publicacion (publicacion_id, url, orden) VALUES
                    ('05300000-0000-0000-0000-0000000000b2', 'https://cdn/segunda.png', 2),
                    ('05300000-0000-0000-0000-0000000000b2', 'https://cdn/portada.png', 1);

                INSERT INTO pedido (id, publicacion_id, comprador_id, vendedor_id, precio, costo_entrega, metodo_pago,
                                    tipo_entrega, estado, creado_en) VALUES
                    ('05300000-0000-0000-0000-0000000000c1', '05300000-0000-0000-0000-0000000000b1',
                     '05300000-0000-0000-0000-000000000002', '05300000-0000-0000-0000-000000000001', 1000, 0,
                     'Transferencia', 'Encomienda', 'Pagado', '2026-12-01T10:00:00Z'),
                    ('05300000-0000-0000-0000-0000000000c2', '05300000-0000-0000-0000-0000000000b2',
                     '05300000-0000-0000-0000-000000000002', '05300000-0000-0000-0000-000000000001', 1000, 120,
                     'Transferencia', 'Encomienda', 'Pendiente', '2026-12-05T10:00:00Z');
                """);
        }
    }
}
