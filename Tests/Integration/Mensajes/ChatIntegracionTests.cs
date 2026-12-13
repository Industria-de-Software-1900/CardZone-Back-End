using Application.Common.Interfaces;
using Application.Features.Bloqueos.Services;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Mensajes.Services;
using Application.Features.Mensajes.Validators;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Integration.Mensajes;

/// <summary>
/// HU-07.1 contra Postgres real: bandeja (interlocutor, último mensaje, no leídos, orden), historial con límite,
/// marca de leído y envío que actualiza ultimo_mensaje_en.
/// </summary>
public class ChatIntegracionTests : IClassFixture<ChatIntegracionTests.DatosFixture>
{
    private static Guid U(int n) => Guid.Parse($"10000000-0000-0000-0000-{n:D12}");
    private static Guid P(int n) => Guid.Parse($"20000000-0000-0000-0000-{n:D12}");
    private static Guid C(int n) => Guid.Parse($"30000000-0000-0000-0000-{n:D12}");
    private static readonly Guid Vendedor = U(1);
    private static readonly Guid Comprador = U(2);
    private static readonly Guid OtroComprador = U(3);

    private readonly DatosFixture _fixture;

    public ChatIntegracionTests(DatosFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Listar_Vendedor_VeAmbosChatsConInterlocutorUltimoMensajeYNoLeidos()
    {
        await using var db = _fixture.CrearDbContext();

        var chats = await new ConversacionesReadRepository(db).ListarAsync(Vendedor);

        chats.Select(c => c.Id).Should().ContainInOrder(C(1), C(2)); // C1 tiene el mensaje más reciente
        var c1 = chats.Single(c => c.Id == C(1));
        c1.Interlocutor.Should().Be(new InterlocutorDto(Comprador, "usuario2"));
        c1.Publicacion.Titulo.Should().Be("Carta 1");
        c1.Publicacion.FotoUrl.Should().Be("https://cdn.cardzone.hn/p1.webp");
        c1.Publicacion.Precio.Should().Be(1000m);
        c1.UltimoMensaje.Should().Be(new UltimoMensajeDto(null, true, DateTimeOffset.Parse("2026-12-10T12:00:00Z")));
        c1.NoLeidos.Should().Be(2); // los del comprador sin leer; los propios no cuentan

        var c2 = chats.Single(c => c.Id == C(2));
        c2.UltimoMensaje.Should().BeNull();
        c2.NoLeidos.Should().Be(0);
    }

    [Fact]
    public async Task Listar_Comprador_ElInterlocutorEsElVendedorYNoVeChatsAjenos()
    {
        await using var db = _fixture.CrearDbContext();

        var chats = await new ConversacionesReadRepository(db).ListarAsync(OtroComprador);

        chats.Select(c => c.Id).Should().BeEquivalentTo([C(2), C(4)]);
        chats.Should().OnlyContain(c => c.Interlocutor == new InterlocutorDto(Vendedor, "usuario1"));
        (await new ConversacionesReadRepository(db).ObtenerAsync(C(1), OtroComprador)).Should().BeNull();
    }

    [Fact]
    public async Task ListarMensajes_ConLimite_DevuelveLosUltimosEnOrdenCronologico()
    {
        await using var db = _fixture.CrearDbContext();

        var mensajes = await new ConversacionesReadRepository(db).ListarMensajesAsync(C(3), 2);

        mensajes.Select(m => m.Texto).Should().Equal("m2", "m3");
    }

    [Fact]
    public async Task MarcarLeidos_SoloLosDelOtroParticipante()
    {
        await using (var db = _fixture.CrearDbContext())
        {
            var marcados = await new MensajeRepository(db).MarcarLeidosAsync(C(3), Comprador, DateTimeOffset.UtcNow);
            marcados.Should().Be(2); // m1 y m3 son del vendedor; m2 es del comprador
        }

        await using var lectura = _fixture.CrearDbContext();
        var pendientes = await lectura.Mensajes.AsNoTracking()
            .Where(m => m.ConversacionId == C(3) && m.LeidoEn == null)
            .Select(m => m.Texto)
            .ToListAsync();
        pendientes.Should().Equal("m2");
    }

    [Fact]
    public async Task EnviarTexto_GuardaMensajeYActualizaUltimoMensajeEn()
    {
        var ahora = new DateTimeOffset(2026, 12, 12, 18, 0, 0, TimeSpan.Zero);
        await using (var db = _fixture.CrearDbContext())
        {
            var registrador = new RegistradorMensajes(new MensajeRepository(db), db, Mock.Of<IDifusorMensajesChat>(),
                Mock.Of<IPublicadorEventos>(), NullLogger<RegistradorMensajes>.Instance);
            var caso = new EnviarMensajeTexto(new ConversacionRepository(db), registrador,
                new EnviarMensajeTextoRequestValidator(), new VerificadorBloqueo(new BloqueoRepository(db)),
                new PalabrasRiesgoProvider(db), new FakeTimeProvider(ahora));

            var dto = await caso.EjecutarAsync(OtroComprador, C(4), new EnviarMensajeTextoRequest("¿Precio final?"));
            dto.EnviadoEn.Should().Be(ahora);
        }

        await using var lectura = _fixture.CrearDbContext();
        (await lectura.Conversaciones.AsNoTracking().SingleAsync(c => c.Id == C(4))).UltimoMensajeEn.Should().Be(ahora);
        (await lectura.Mensajes.AsNoTracking().SingleAsync(m => m.ConversacionId == C(4))).Texto.Should().Be("¿Precio final?");
    }

    [Fact]
    public async Task Abrir_DosVecesLaMisma_ElUnicoDeLaTablaLoImpide()
    {
        await using var db = _fixture.CrearDbContext();
        db.Conversaciones.Add(Conversacion.Crear(P(1), Comprador, Vendedor, DateTimeOffset.UtcNow));

        var accion = () => db.SaveChangesAsync();

        await accion.Should().ThrowAsync<DbUpdateException>();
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
                FROM generate_series(1, 3) AS i;

                INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                         precio, modalidad, ciudad, estado)
                SELECT ('20000000-0000-0000-0000-' || lpad(i::text, 12, '0'))::uuid,
                       '10000000-0000-0000-0000-000000000001', c.id, 'Carta', 'Carta ' || i, 'LP',
                       1000.00, 'Venta', 'Tegucigalpa', 'Activa'
                FROM generate_series(1, 4) AS i
                JOIN categoria c ON c.codigo = 'cartas-tcg';

                INSERT INTO foto_publicacion (publicacion_id, url, orden, es_reverso) VALUES
                    ('20000000-0000-0000-0000-000000000001', 'https://cdn.cardzone.hn/p1-reverso.webp', 2, true),
                    ('20000000-0000-0000-0000-000000000001', 'https://cdn.cardzone.hn/p1.webp', 1, false);

                INSERT INTO conversacion (id, publicacion_id, comprador_id, vendedor_id, creado_en, ultimo_mensaje_en) VALUES
                    ('30000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001',
                     '10000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000001', '2026-12-01T00:00:00Z', '2026-12-10T12:00:00Z'),
                    ('30000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000002',
                     '10000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000001', '2026-12-05T00:00:00Z', NULL),
                    ('30000000-0000-0000-0000-000000000003', '20000000-0000-0000-0000-000000000003',
                     '10000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000001', '2026-11-01T00:00:00Z', '2026-11-03T00:00:00Z'),
                    ('30000000-0000-0000-0000-000000000004', '20000000-0000-0000-0000-000000000004',
                     '10000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000001', '2026-10-01T00:00:00Z', NULL);

                INSERT INTO mensaje (conversacion_id, autor_id, texto, foto_url, enviado_en, leido_en) VALUES
                    ('30000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000002', 'Hola', NULL, '2026-12-10T10:00:00Z', NULL),
                    ('30000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', 'Buenas', NULL, '2026-12-10T11:00:00Z', NULL),
                    ('30000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000002', NULL, 'https://cdn.cardzone.hn/chat/f.webp', '2026-12-10T12:00:00Z', NULL),
                    ('30000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000001', 'm1', NULL, '2026-11-01T10:00:00Z', NULL),
                    ('30000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000002', 'm2', NULL, '2026-11-02T10:00:00Z', NULL),
                    ('30000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000001', 'm3', NULL, '2026-11-03T10:00:00Z', NULL);
                """);
        }
    }
}
