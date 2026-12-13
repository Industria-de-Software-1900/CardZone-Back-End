using Application.Common.Interfaces;
using Application.Features.Bloqueos.Services;
using Application.Features.Bloqueos.Validators;
using Application.Features.Bloqueos.DTOs;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Mensajes.Services;
using Application.Features.Mensajes.Validators;
using CardZone.Infrastructure.Persistence;
using Core.Exceptions;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Integration.Bloqueos;

/// <summary>
/// HU-07.3 contra Postgres real: palabras de riesgo del seed, mensajes marcados, lista de bloqueos y
/// banderas de bloqueo en la bandeja; con bloqueo no se envía.
/// </summary>
public class RiesgoYBloqueoIntegracionTests : IClassFixture<RiesgoYBloqueoIntegracionTests.DatosFixture>
{
    private static Guid U(int n) => Guid.Parse($"10000000-0000-0000-0000-{n:D12}");
    private static Guid C(int n) => Guid.Parse($"30000000-0000-0000-0000-{n:D12}");
    private static readonly Guid Vendedor = U(1);
    private static readonly Guid Comprador = U(2);
    private static readonly Guid Bloqueador = U(3);
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 18, 0, 0, TimeSpan.Zero);

    private readonly DatosFixture _fixture;

    public RiesgoYBloqueoIntegracionTests(DatosFixture fixture)
    {
        _fixture = fixture;
    }

    private static ICurrentUserService Usuario(Guid id)
    {
        var mock = new Mock<ICurrentUserService>();
        mock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(id);
        return mock.Object;
    }

    private static EnviarMensajeTexto EnviarTexto(AppDbContext db) => new(
        new ConversacionRepository(db),
        new RegistradorMensajes(new MensajeRepository(db), db, Mock.Of<IDifusorMensajesChat>(),
            Mock.Of<IPublicadorEventos>(), NullLogger<RegistradorMensajes>.Instance),
        new EnviarMensajeTextoRequestValidator(),
        new VerificadorBloqueo(new BloqueoRepository(db)),
        new PalabrasRiesgoProvider(db),
        new FakeTimeProvider(Ahora));

    [Fact]
    public async Task PalabrasRiesgo_DelSeed_SeLeenNormalizadas()
    {
        await using var db = _fixture.CrearDbContext();

        var palabras = await new PalabrasRiesgoProvider(db).ObtenerActivasAsync();

        palabras.Should().BeEquivalentTo(["whatsapp", "tigo money", "paypal", "fuera de la app", "deposito directo"]);
    }

    [Fact]
    public async Task EnviarTexto_ConPalabraDeRiesgo_QuedaMarcadoEnElHistorial()
    {
        await using (var db = _fixture.CrearDbContext())
        {
            await EnviarTexto(db).EjecutarAsync(Vendedor, C(1), new EnviarMensajeTextoRequest("Mejor por PayPal"));
            await EnviarTexto(db).EjecutarAsync(Comprador, C(1), new EnviarMensajeTextoRequest("Prefiero pagar en la app"));
        }

        await using var lectura = _fixture.CrearDbContext();
        var historial = await new ConversacionesReadRepository(lectura).ListarMensajesAsync(C(1), 10);
        // Misma hora en los dos (reloj fijo): se compara sin orden.
        historial.Select(m => (m.Texto, m.MarcadoRiesgo)).Should().BeEquivalentTo(new[] {
            ("Mejor por PayPal", true), ("Prefiero pagar en la app", false) });
    }

    [Fact]
    public async Task EnviarTexto_ConBloqueo_LanzaUsuarioBloqueado()
    {
        await using var db = _fixture.CrearDbContext();

        // U3 bloqueó al vendedor: el vendedor tampoco puede escribirle.
        var accion = () => EnviarTexto(db).EjecutarAsync(Vendedor, C(2), new EnviarMensajeTextoRequest("hola"));

        (await accion.Should().ThrowAsync<ReglaNegocioException>()).Which.Codigo.Should().Be("USUARIO_BLOQUEADO");
    }

    [Fact]
    public async Task Bandeja_MuestraQuienBloqueoAQuien()
    {
        await using var db = _fixture.CrearDbContext();
        var repo = new ConversacionesReadRepository(db);

        var delBloqueador = (await repo.ListarAsync(Bloqueador)).Single(c => c.Id == C(2));
        var delVendedor = (await repo.ListarAsync(Vendedor)).Single(c => c.Id == C(2));
        var sinBloqueo = (await repo.ListarAsync(Comprador)).Single(c => c.Id == C(1));

        (delBloqueador.BloqueadoPorMi, delBloqueador.BloqueadoPorOtro).Should().Be((true, false));
        (delVendedor.BloqueadoPorMi, delVendedor.BloqueadoPorOtro).Should().Be((false, true));
        (sinBloqueo.BloqueadoPorMi, sinBloqueo.BloqueadoPorOtro).Should().Be((false, false));
    }

    [Fact]
    public async Task BloquearListarYDesbloquear_FlujoCompleto()
    {
        await using (var db = _fixture.CrearDbContext())
        {
            var bloquear = new BloquearUsuario(new BloqueoRepository(db), new BloquearUsuarioRequestValidator(),
                Usuario(Comprador), db, new FakeTimeProvider(Ahora));
            await bloquear.EjecutarAsync(new BloquearUsuarioRequest(U(4)));
            await bloquear.EjecutarAsync(new BloquearUsuarioRequest(U(4))); // idempotente
        }

        await using (var db = _fixture.CrearDbContext())
        {
            var lista = await new BloqueosReadRepository(db).ListarAsync(Comprador);
            lista.Should().ContainSingle().Which.Should().Be(new UsuarioBloqueadoDto(U(4), "usuario4", Ahora));
        }

        await using (var db = _fixture.CrearDbContext())
        {
            var desbloquear = new DesbloquearUsuario(new BloqueoRepository(db), Usuario(Comprador), db);
            await desbloquear.EjecutarAsync(U(4));
            await desbloquear.EjecutarAsync(U(4)); // idempotente
        }

        await using var lectura = _fixture.CrearDbContext();
        (await new BloqueosReadRepository(lectura).ListarAsync(Comprador)).Should().BeEmpty();
    }

    public class DatosFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync("""
                INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email)
                SELECT ('10000000-0000-0000-0000-' || lpad(i::text, 12, '0'))::uuid, 'usuario' || i, 'Tegucigalpa',
                       'u' || i || '@cz.hn', 'U' || i || '@CZ.HN'
                FROM generate_series(1, 4) AS i;

                INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                         precio, modalidad, ciudad, estado)
                SELECT ('20000000-0000-0000-0000-' || lpad(i::text, 12, '0'))::uuid,
                       '10000000-0000-0000-0000-000000000001', c.id, 'Carta', 'Carta ' || i, 'LP',
                       1000.00, 'Venta', 'Tegucigalpa', 'Activa'
                FROM generate_series(1, 2) AS i
                JOIN categoria c ON c.codigo = 'cartas-tcg';

                INSERT INTO conversacion (id, publicacion_id, comprador_id, vendedor_id) VALUES
                    ('30000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001',
                     '10000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000001'),
                    ('30000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000002',
                     '10000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000001');

                INSERT INTO bloqueo (usuario_id, bloqueado_id) VALUES
                    ('10000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000001');
                """);
        }
    }
}
