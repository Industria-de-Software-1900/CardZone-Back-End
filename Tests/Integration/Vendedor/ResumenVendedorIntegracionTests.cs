using Application.Common.Interfaces;
using Application.Features.Vendedor.Services;
using CardZone.Contracts.Vendedor;
using Core.Rules;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Integration.Vendedor;

/// <summary>
/// HU-10.2 contra Postgres real: pedidos de varios estados y meses (incluido el borde UTC-6),
/// comprobantes y ofertas, más datos de otro vendedor que no deben contarse.
/// </summary>
public class ResumenVendedorIntegracionTests : IClassFixture<ResumenVendedorIntegracionTests.DatosVendedorFixture>
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 11, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid VendedorId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid OtroVendedorId = Guid.Parse("10000000-0000-0000-0000-000000000003");
    private static readonly Guid SinDatosId = Guid.Parse("10000000-0000-0000-0000-000000000004");

    private readonly DatosVendedorFixture _fixture;

    public ResumenVendedorIntegracionTests(DatosVendedorFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<ResumenVendedorResponse> ObtenerAsync(Guid vendedorId)
    {
        await using var dbContext = _fixture.CrearDbContext();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(vendedorId);

        // Las ofertas del fixture se insertan con creada_en = now(): el repositorio usa el reloj real para su plazo de 48 h.
        return await new ObtenerResumenVendedor(
                new ResumenVendedorReadRepository(dbContext, TimeProvider.System), currentUser.Object, new FakeTimeProvider(Ahora))
            .EjecutarAsync();
    }

    private static int Cantidad(ResumenVendedorResponse r, string tipo) => r.Acciones.Single(a => a.Tipo == tipo).Cantidad;

    [Fact]
    public async Task ObtenerResumen_VentasDelMes_CuentaSoloEstadosFirmesDelMesHondurenio()
    {
        var resumen = await ObtenerAsync(VendedorId);

        // p01 Completado 1100 · p02 Pagado 500 · p03 Enviado contra entrega 1000 · p06 Recibido 400 (01-dic 00:00 HN).
        // Fuera: p04 noviembre, p05 30-nov 23:59 HN, p07/p08 Pendiente, p09 Cancelado, p10 EnDisputa.
        resumen.VentasMes.Should().Be(new VentasMesDto("2026-12", 4, 3000.00m, "HNL"));
    }

    [Fact]
    public async Task ObtenerResumen_PorCobrar_SumaPendientesYContraEntregaSinEntregar()
    {
        var resumen = await ObtenerAsync(VendedorId);

        // p07 Pendiente 2500 · p08 Pendiente contra entrega 600 · p03 Enviado contra entrega 1000
        resumen.PorCobrar.Should().Be(new PorCobrarDto(3, 4100.00m, "HNL"));
    }

    [Fact]
    public async Task ObtenerResumen_Acciones_CuentaComprobantesEnviosYOfertasDelVendedor()
    {
        var resumen = await ObtenerAsync(VendedorId);

        Cantidad(resumen, TiposAccionPendiente.ComprobantesPorConfirmar).Should().Be(1); // t01 (no el destacado ni otro vendedor)
        Cantidad(resumen, TiposAccionPendiente.PedidosPorEnviar).Should().Be(2);         // p02 Pagado, p08 contra entrega
        Cantidad(resumen, TiposAccionPendiente.OfertasSinResponder).Should().Be(1);      // o01 (no la suya ni la rechazada)
    }

    [Fact]
    public async Task ObtenerResumen_OtroVendedor_SoloVeSusDatos()
    {
        var resumen = await ObtenerAsync(OtroVendedorId);

        resumen.VentasMes.Should().Be(new VentasMesDto("2026-12", 2, 5100.00m, "HNL"));
        resumen.PorCobrar.Should().Be(new PorCobrarDto(0, 0m, "HNL"));
        resumen.Acciones.Select(a => a.Cantidad).Should().Equal(1, 1, 1);
    }

    [Fact]
    public async Task ObtenerResumen_VendedorSinDatos_DevuelveCeros()
    {
        var resumen = await ObtenerAsync(SinDatosId);

        resumen.VentasMes.Should().Be(new VentasMesDto("2026-12", 0, 0m, "HNL"));
        resumen.PorCobrar.Should().Be(new PorCobrarDto(0, 0m, "HNL"));
        resumen.Acciones.Should().OnlyContain(a => a.Cantidad == 0);
    }

    [Fact]
    public void RangoDelFixture_EsDiciembreEnHoraDeHonduras()
    {
        MesHonduras.RangoUtc(Ahora).Should().Be((
            new DateTimeOffset(2026, 12, 1, 6, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2027, 1, 1, 6, 0, 0, TimeSpan.Zero)));
    }

    /// <summary>Vendedor ...01 (pedidos p01-p10), comprador ...02, otro vendedor ...03 (p11, p12), sin datos ...04.</summary>
    public class DatosVendedorFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync("""
                INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email) VALUES
                    ('10000000-0000-0000-0000-000000000001', 'vendedor', 'Tegucigalpa', 'v@cz.hn', 'V@CZ.HN'),
                    ('10000000-0000-0000-0000-000000000002', 'comprador', 'Tegucigalpa', 'c@cz.hn', 'C@CZ.HN'),
                    ('10000000-0000-0000-0000-000000000003', 'otro', 'San Pedro Sula', 'o@cz.hn', 'O@CZ.HN'),
                    ('10000000-0000-0000-0000-000000000004', 'nuevo', 'Tegucigalpa', 'n@cz.hn', 'N@CZ.HN');

                INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                         precio, modalidad, ciudad, estado)
                SELECT ('20000000-0000-0000-0000-' || lpad(i::text, 12, '0'))::uuid,
                       CASE WHEN i <= 10 THEN '10000000-0000-0000-0000-000000000001'
                            ELSE '10000000-0000-0000-0000-000000000003' END::uuid,
                       1, 'Carta', 'Carta ' || i, 'NM', 100, 'Venta', 'Tegucigalpa', 'Vendida'
                FROM generate_series(1, 12) AS i;

                INSERT INTO pedido (id, publicacion_id, comprador_id, vendedor_id, precio, costo_entrega,
                                    metodo_pago, tipo_entrega, estado, creado_en)
                SELECT ('30000000-0000-0000-0000-' || lpad(p.n::text, 12, '0'))::uuid,
                       ('20000000-0000-0000-0000-' || lpad(p.n::text, 12, '0'))::uuid,
                       '10000000-0000-0000-0000-000000000002',
                       CASE WHEN p.n <= 10 THEN '10000000-0000-0000-0000-000000000001'
                            ELSE '10000000-0000-0000-0000-000000000003' END::uuid,
                       p.precio, p.envio, p.metodo, 'Encomienda', p.estado, p.creado::timestamptz
                FROM (VALUES
                    (1,  1000.00, 100.00, 'Transferencia', 'Completado', '2026-12-05T12:00:00Z'),
                    (2,   500.00,   0.00, 'Transferencia', 'Pagado',     '2026-12-10T12:00:00Z'),
                    (3,   800.00, 200.00, 'ContraEntrega', 'Enviado',    '2026-12-08T12:00:00Z'),
                    (4,  2000.00,   0.00, 'Transferencia', 'Completado', '2026-11-20T12:00:00Z'),
                    (5,   300.00,   0.00, 'Transferencia', 'Completado', '2026-12-01T05:59:59Z'),
                    (6,   400.00,   0.00, 'Efectivo',      'Recibido',   '2026-12-01T06:00:00Z'),
                    (7,  2300.00, 200.00, 'Transferencia', 'Pendiente',  '2026-12-09T12:00:00Z'),
                    (8,   600.00,   0.00, 'ContraEntrega', 'Pendiente',  '2026-12-09T12:00:00Z'),
                    (9,   900.00,   0.00, 'Transferencia', 'Cancelado',  '2026-12-03T12:00:00Z'),
                    (10,  700.00,   0.00, 'Transferencia', 'EnDisputa',  '2026-12-04T12:00:00Z'),
                    (11, 5000.00,   0.00, 'Transferencia', 'Completado', '2026-12-02T12:00:00Z'),
                    (12,  100.00,   0.00, 'Transferencia', 'Pagado',     '2026-12-06T12:00:00Z')
                ) AS p(n, precio, envio, metodo, estado, creado);

                INSERT INTO transaccion (id, usuario_id, pedido_id, concepto, monto, metodo, estado) VALUES
                    ('40000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000002',
                     '30000000-0000-0000-0000-000000000007', 'Pedido', 2500.00, 'Transferencia', 'ComprobanteEnviado'),
                    ('40000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002',
                     '30000000-0000-0000-0000-000000000002', 'Pedido', 500.00, 'Transferencia', 'Confirmada'),
                    ('40000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000001',
                     NULL, 'Destacado', 1.00, 'Transferencia', 'ComprobanteEnviado'),
                    ('40000000-0000-0000-0000-000000000004', '10000000-0000-0000-0000-000000000002',
                     '30000000-0000-0000-0000-000000000012', 'Pedido', 100.00, 'Transferencia', 'ComprobanteEnviado');

                INSERT INTO conversacion (id, publicacion_id, comprador_id, vendedor_id) VALUES
                    ('50000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001',
                     '10000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000001'),
                    ('50000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000011',
                     '10000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000003');

                INSERT INTO oferta (conversacion_id, autor_id, monto, estado) VALUES
                    ('50000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000002', 900.00, 'Pendiente'),
                    ('50000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000002', 800.00, 'Rechazada'),
                    ('50000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', 950.00, 'Pendiente'),
                    ('50000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002', 4000.00, 'Pendiente');
                """);
        }
    }
}
