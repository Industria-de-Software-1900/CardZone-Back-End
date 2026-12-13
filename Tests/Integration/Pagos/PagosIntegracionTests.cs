using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Notificaciones.Services;
using Application.Features.Pagos.Services;
using CardZone.Tests.Fakes;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Integration.Pagos;

/// <summary>
/// HU-10.1 contra Postgres real: confirmación, rechazo con motivo y nuevo comprobante, y alerta única
/// a moderación cuando vence el plazo. Cada test usa su propio pedido.
/// </summary>
public class PagosIntegracionTests : IClassFixture<PagosIntegracionTests.DatosPagosFixture>
{
    private static readonly Guid CompradorId = Guid.Parse("11000000-0000-0000-0000-000000000002");
    private static readonly Guid VendedorId = Guid.Parse("11000000-0000-0000-0000-000000000001");
    private static readonly Guid AdminId = Guid.Parse("11000000-0000-0000-0000-000000000003");
    private static readonly Guid PedidoConfirmar = Pedido(1);
    private static readonly Guid PedidoRechazar = Pedido(2);
    private static readonly Guid PedidoVencido = Pedido(3);
    private static readonly Guid PedidoEnPlazo = Pedido(4);
    private static readonly byte[] BytesPdf = "%PDF-1.7\n%prueba\n"u8.ToArray();

    private readonly DatosPagosFixture _fixture;
    private readonly AlmacenamientoArchivosEnMemoria _almacenamiento = new();
    private readonly FakeTimeProvider _tiempo = new(DateTimeOffset.UtcNow);

    public PagosIntegracionTests(DatosPagosFixture fixture)
    {
        _fixture = fixture;
    }

    private static Guid Pedido(int n) => Guid.Parse($"31000000-0000-0000-0000-{n:D12}");

    private PagoPorTransferenciaService Servicio(AppDbContext db) =>
        new(new PagoWriteRepository(db), _almacenamiento, db, _tiempo, Mock.Of<IPublicadorEventos>());

    /// <summary>Cada paso con su propio DbContext, como solicitudes HTTP distintas.</summary>
    private async Task EnSolicitudAsync(Func<AppDbContext, PagoPorTransferenciaService, Task> paso)
    {
        await using var db = _fixture.CrearDbContext();
        await paso(db, Servicio(db));
    }

    private async Task SubirAsync(Guid pedidoId) =>
        await EnSolicitudAsync(async (db, servicio) =>
        {
            var pedido = await new PagoWriteRepository(db).ObtenerPedidoAsync(pedidoId);
            await servicio.RegistrarComprobanteAsync(pedido!,
                new ArchivoSubido(new MemoryStream(BytesPdf), "pago.pdf", "application/pdf", BytesPdf.Length));
        });

    private async Task<global::Application.Features.Pagos.DTOs.DatosPagoPedido> LeerAsync(Guid pedidoId)
    {
        await using var db = _fixture.CrearDbContext();
        return (await new PagoReadRepository(db).ObtenerAsync(pedidoId))!;
    }

    [Fact]
    public async Task Confirmar_TrasSubirComprobante_PedidoPagadoConHistorial()
    {
        // Arrange
        await SubirAsync(PedidoConfirmar);

        // Act
        await EnSolicitudAsync(async (db, servicio) =>
        {
            var pedido = await new PagoWriteRepository(db).ObtenerPedidoAsync(PedidoConfirmar);
            await servicio.ConfirmarAsync(pedido!, VendedorId);
        });

        // Assert
        var datos = await LeerAsync(PedidoConfirmar);
        datos.EstadoTransaccion.Should().Be(EstadosTransaccion.Confirmada);
        datos.Total.Should().Be(2500m);
        datos.ComprobanteUrl.Should().EndWith(".pdf");

        await using var db = _fixture.CrearDbContext();
        var pedido = await db.Pedidos.AsNoTracking().SingleAsync(p => p.Id == PedidoConfirmar);
        pedido.Estado.Should().Be(EstadosPedido.Pagado);
        var historial = await db.HistorialEstadosPedido.AsNoTracking()
            .Where(h => h.PedidoId == PedidoConfirmar).ToListAsync();
        historial.Should().ContainSingle(h => h.EstadoAnterior == EstadosPedido.Pendiente
                                              && h.EstadoNuevo == EstadosPedido.Pagado
                                              && h.UsuarioId == VendedorId);
        var pago = await db.Transacciones.AsNoTracking().SingleAsync(t => t.PedidoId == PedidoConfirmar);
        pago.ConfirmadaPor.Should().Be(VendedorId);
        pago.Monto.Should().Be(2500m);
        pago.UsuarioId.Should().Be(CompradorId);
    }

    [Fact]
    public async Task Rechazar_ConMotivo_PedidoNoAvanzaYPermiteNuevoComprobante()
    {
        // Arrange
        await SubirAsync(PedidoRechazar);

        // Act
        await EnSolicitudAsync(async (db, servicio) =>
        {
            var pedido = await new PagoWriteRepository(db).ObtenerPedidoAsync(PedidoRechazar);
            await servicio.RechazarAsync(pedido!, VendedorId, "No llegó la transferencia");
        });

        // Assert
        var rechazado = await LeerAsync(PedidoRechazar);
        rechazado.EstadoTransaccion.Should().Be(EstadosTransaccion.Rechazada);
        rechazado.NotaUltimoRechazo.Should().Be("Comprobante rechazado: No llegó la transferencia");
        MapeoPago.AResponse(rechazado, "comprador").MotivoRechazo.Should().Be("No llegó la transferencia");

        await using (var db = _fixture.CrearDbContext())
        {
            (await db.Pedidos.AsNoTracking().SingleAsync(p => p.Id == PedidoRechazar))
                .Estado.Should().Be(EstadosPedido.Pendiente);
        }

        // El comprador sube otro: el último pago vuelve a estar en revisión.
        _tiempo.Advance(TimeSpan.FromMinutes(5));
        await SubirAsync(PedidoRechazar);
        (await LeerAsync(PedidoRechazar)).EstadoTransaccion.Should().Be(EstadosTransaccion.ComprobanteEnviado);
    }

    [Fact]
    public async Task AlertarSinRespuesta_PlazoVencido_NotificaAlAdminUnaSolaVez()
    {
        // Arrange: vencido hace 49 h; el otro está dentro del plazo (10 h).
        var ahora = DateTimeOffset.UtcNow;
        var alertar = async () =>
        {
            await using var db = _fixture.CrearDbContext();
            var tiempo = new FakeTimeProvider(ahora);
            var notificaciones = new NotificacionService(
                new NotificacionWriteRepository(db), new NotificacionReadRepository(db),
                new PreferenciaNotificacionReadRepository(db), Array.Empty<IEnviadorNotificacion>(), db, tiempo,
                NullLogger<NotificacionService>.Instance);
            return await new AlertarPagosSinRespuesta(new PagosSinRespuestaReadRepository(db), notificaciones, tiempo)
                .EjecutarAsync();
        };

        // Act
        await alertar();
        await alertar(); // segunda vuelta del worker: no duplica

        // Assert
        await using var db = _fixture.CrearDbContext();
        var alertas = await db.Notificaciones.AsNoTracking()
            .Where(n => n.Tipo == TiposNotificacion.PagoSinRespuesta)
            .ToListAsync();
        alertas.Where(n => n.Enlace == $"/pedidos/{PedidoVencido}")
            .Should().ContainSingle().Which.UsuarioId.Should().Be(AdminId);
        alertas.Should().NotContain(n => n.Enlace == $"/pedidos/{PedidoEnPlazo}");
    }

    /// <summary>Vendedor ...01, comprador ...02, admin ...03; pedidos Pendiente por transferencia ...01-...04.</summary>
    public class DatosPagosFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync("""
                INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email) VALUES
                    ('11000000-0000-0000-0000-000000000001', 'vendedor', 'Tegucigalpa', 'v@cz.hn', 'V@CZ.HN'),
                    ('11000000-0000-0000-0000-000000000002', 'comprador', 'Tegucigalpa', 'c@cz.hn', 'C@CZ.HN'),
                    ('11000000-0000-0000-0000-000000000003', 'moderador', 'Tegucigalpa', 'a@cz.hn', 'A@CZ.HN');

                INSERT INTO usuario_rol (usuario_id, rol_id)
                SELECT '11000000-0000-0000-0000-000000000003', id FROM rol WHERE name = 'Administrador';

                INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                         precio, modalidad, ciudad, estado)
                SELECT ('21000000-0000-0000-0000-' || lpad(i::text, 12, '0'))::uuid,
                       '11000000-0000-0000-0000-000000000001', 1, 'Carta', 'Carta ' || i, 'NM', 100,
                       'Venta', 'Tegucigalpa', 'Activa'
                FROM generate_series(1, 4) AS i;

                INSERT INTO pedido (id, publicacion_id, comprador_id, vendedor_id, precio, costo_entrega,
                                    metodo_pago, tipo_entrega, estado)
                SELECT ('31000000-0000-0000-0000-' || lpad(i::text, 12, '0'))::uuid,
                       ('21000000-0000-0000-0000-' || lpad(i::text, 12, '0'))::uuid,
                       '11000000-0000-0000-0000-000000000002', '11000000-0000-0000-0000-000000000001',
                       2300.00, 200.00, 'Transferencia', 'Encomienda', 'Pendiente'
                FROM generate_series(1, 4) AS i;

                INSERT INTO transaccion (usuario_id, pedido_id, concepto, monto, metodo, estado, comprobante_url, creada_en) VALUES
                    ('11000000-0000-0000-0000-000000000002', '31000000-0000-0000-0000-000000000003', 'Pedido', 2500.00,
                     'Transferencia', 'ComprobanteEnviado', 'https://media.test/c3.jpg', now() - interval '49 hours'),
                    ('11000000-0000-0000-0000-000000000002', '31000000-0000-0000-0000-000000000004', 'Pedido', 2500.00,
                     'Transferencia', 'ComprobanteEnviado', 'https://media.test/c4.jpg', now() - interval '10 hours');
                """);
        }
    }
}
