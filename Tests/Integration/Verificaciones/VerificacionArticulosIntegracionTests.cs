using Application.Common.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Services;
using Application.Features.Verificaciones.DTOs;
using Application.Features.Verificaciones.Services;
using Application.Features.Verificaciones.Validators;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Core.Enums;
using Core.Exceptions;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Integration.Verificaciones;

/// <summary>
/// HU-04.2 contra Postgres real: solicitar → cola del verificador → detalle (EnRevision) → reporte,
/// y el estado que ve el vendedor en "mis publicaciones".
/// </summary>
public class VerificacionArticulosIntegracionTests : IClassFixture<VerificacionArticulosIntegracionTests.DatosFixture>
{
    private static Guid U(int n) => Guid.Parse($"10000000-0000-0000-0000-{n:D12}");
    private static Guid P(int n) => Guid.Parse($"20000000-0000-0000-0000-{n:D12}");
    private static readonly Guid Vendedor = U(1);
    private static readonly Guid Verificador = U(2);
    private static readonly Guid OtroVerificador = U(3);
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly DatosFixture _fixture;

    public VerificacionArticulosIntegracionTests(DatosFixture fixture)
    {
        _fixture = fixture;
    }

    private static ICurrentUserService Usuario(Guid id)
    {
        var mock = new Mock<ICurrentUserService>();
        mock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(id);
        return mock.Object;
    }

    private static Task<EstadoVerificacionDto> SolicitarAsync(AppDbContext db, Guid publicacionId) =>
        new SolicitarVerificacion(
                new ObtenedorPublicacionPropia(new PublicacionWriteRepository(db), Usuario(Vendedor)),
                new SolicitudVerificacionRepository(db), db, new FakeTimeProvider(Ahora))
            .EjecutarAsync(publicacionId);

    private static Task<DetalleVerificacionDto> AbrirAsync(AppDbContext db, Guid solicitudId, Guid verificador) =>
        new ObtenerDetalleVerificacion(
                new SolicitudVerificacionRepository(db), new VerificacionesReadRepository(db), Usuario(verificador), db)
            .EjecutarAsync(solicitudId);

    private static Task ReportarAsync(AppDbContext db, Guid solicitudId, RegistrarReporteRequest request) =>
        new RegistrarReporteVerificacion(
                new SolicitudVerificacionRepository(db), new ReporteVerificacionRepository(db),
                new PublicacionWriteRepository(db), new CatalogosPublicacionReadRepository(db),
                new RegistrarReporteRequestValidator(), Usuario(Verificador), db, new FakeTimeProvider(Ahora),
                Mock.Of<IPublicadorEventos>())
            .EjecutarAsync(solicitudId, request);

    private async Task<Guid> SolicitudAbiertaDe(Guid publicacionId)
    {
        await using var db = _fixture.CrearDbContext();
        return await db.SolicitudesVerificacion
            .Where(s => s.PublicacionId == publicacionId &&
                        (s.Estado == EstadoSolicitudVerificacion.Pendiente || s.Estado == EstadoSolicitudVerificacion.EnRevision))
            .Select(s => s.Id)
            .SingleAsync();
    }

    private async Task<EstadoVerificacionDto?> EstadoEnMisPublicaciones(Guid publicacionId)
    {
        await using var db = _fixture.CrearDbContext();
        var pagina = await new MisPublicacionesReadRepository(db)
            .ListarAsync(Vendedor, new MisPublicacionesQuery { TamanoPagina = 50 });
        return pagina.Items.Single(p => p.Id == publicacionId).Verificacion;
    }

    [Fact]
    public async Task FlujoCompleto_Autentico_QuedaVerificadaConSuCondicion()
    {
        await using (var db = _fixture.CrearDbContext())
            (await SolicitarAsync(db, P(1))).Estado.Should().Be("Pendiente");

        (await EstadoEnMisPublicaciones(P(1))).Should().Be(new EstadoVerificacionDto("Pendiente", null));
        var solicitudId = await SolicitudAbiertaDe(P(1));

        await using (var db = _fixture.CrearDbContext())
        {
            var cola = await new VerificacionesReadRepository(db)
                .ListarPendientesAsync(Verificador, new ListarVerificacionesPendientesQuery { Tamano = 50 });
            var item = cola.Items.Single(i => i.Id == solicitudId);
            item.Tipo.Should().Be("Carta");
            item.CondicionDeclarada.Should().Be("LP");
            item.FotoUrl.Should().Be("https://cdn.cardzone.hn/p1-frente.webp");
            item.Vendedor.NombreUsuario.Should().Be("usuario1");
        }

        await using (var db = _fixture.CrearDbContext())
        {
            var detalle = await AbrirAsync(db, solicitudId, Verificador);
            detalle.Estado.Should().Be("EnRevision");
            detalle.Fotos.Select(f => f.Url).Should().Equal(
                "https://cdn.cardzone.hn/p1-frente.webp", "https://cdn.cardzone.hn/p1-reverso.webp");
            detalle.Fotos[1].EsReverso.Should().BeTrue();
        }

        // En revisión por otro: ni la ve en su cola ni puede abrirla.
        await using (var db = _fixture.CrearDbContext())
        {
            var colaOtro = await new VerificacionesReadRepository(db)
                .ListarPendientesAsync(OtroVerificador, new ListarVerificacionesPendientesQuery { Tamano = 50 });
            colaOtro.Items.Should().NotContain(i => i.Id == solicitudId);
            var abrir = () => AbrirAsync(db, solicitudId, OtroVerificador);
            await abrir.Should().ThrowAsync<ConflictoEstadoException>();
        }

        await using (var db = _fixture.CrearDbContext())
            await ReportarAsync(db, solicitudId, new RegistrarReporteRequest(true, "nm", "Holograma original"));

        await using (var db = _fixture.CrearDbContext())
        {
            var publicacion = await db.Publicaciones.AsNoTracking().SingleAsync(p => p.Id == P(1));
            publicacion.CondicionVerificada.Should().Be("NM");
            var reporte = await db.ReportesVerificacion.AsNoTracking().SingleAsync(r => r.SolicitudId == solicitudId);
            reporte.Autenticidad.Should().Be(Autenticidad.Autentico);
            reporte.Fotos.Should().Be("[]");
            var solicitud = await db.SolicitudesVerificacion.AsNoTracking().SingleAsync(s => s.Id == solicitudId);
            solicitud.Estado.Should().Be(EstadoSolicitudVerificacion.Resuelta);
            solicitud.ResueltoEn.Should().Be(Ahora);
        }

        (await EstadoEnMisPublicaciones(P(1))).Should().Be(new EstadoVerificacionDto("Verificada", null));
    }

    [Fact]
    public async Task FlujoCompleto_Rechazo_MuestraMotivoYPermiteVolverASolicitar()
    {
        await using (var db = _fixture.CrearDbContext())
            await SolicitarAsync(db, P(2));
        var solicitudId = await SolicitudAbiertaDe(P(2));

        await using (var db = _fixture.CrearDbContext())
            await ReportarAsync(db, solicitudId, new RegistrarReporteRequest(false, null, "La tipografía no coincide."));

        await using (var db = _fixture.CrearDbContext())
        {
            var reporte = await db.ReportesVerificacion.AsNoTracking().SingleAsync(r => r.SolicitudId == solicitudId);
            reporte.CondicionAsignada.Should().Be("LP");
            reporte.Autenticidad.Should().Be(Autenticidad.Falso);
        }

        (await EstadoEnMisPublicaciones(P(2)))
            .Should().Be(new EstadoVerificacionDto("Rechazada", "La tipografía no coincide."));

        await using (var db = _fixture.CrearDbContext())
            (await SolicitarAsync(db, P(2))).Estado.Should().Be("Pendiente");

        (await EstadoEnMisPublicaciones(P(2))).Should().Be(new EstadoVerificacionDto("Pendiente", null));
    }

    [Fact]
    public async Task Solicitar_DosVeces_LaSegundaEsConflicto()
    {
        await using (var db = _fixture.CrearDbContext())
            await SolicitarAsync(db, P(3));

        await using var otro = _fixture.CrearDbContext();
        var accion = () => SolicitarAsync(otro, P(3));

        await accion.Should().ThrowAsync<ConflictoEstadoException>();
    }

    [Fact]
    public async Task IndiceUnico_SoloUnaSolicitudAbiertaPorPublicacion()
    {
        await using var db = _fixture.CrearDbContext();
        db.SolicitudesVerificacion.Add(SolicitudVerificacion.Crear(P(4), Vendedor, Ahora));
        db.SolicitudesVerificacion.Add(SolicitudVerificacion.Crear(P(4), Vendedor, Ahora));

        var accion = () => db.SaveChangesAsync();

        await accion.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task MisPublicaciones_SinSolicitud_VerificacionNula()
    {
        (await EstadoEnMisPublicaciones(P(5))).Should().BeNull();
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

                INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, descripcion,
                                         condicion_declarada, precio, modalidad, ciudad, estado)
                SELECT ('20000000-0000-0000-0000-' || lpad(i::text, 12, '0'))::uuid,
                       '10000000-0000-0000-0000-000000000001', c.id, 'Carta', 'Carta ' || i, 'Descripción ' || i,
                       'LP', 1000.00, 'Venta', 'Tegucigalpa', 'Activa'
                FROM generate_series(1, 5) AS i
                JOIN categoria c ON c.codigo = 'cartas-tcg';

                INSERT INTO foto_publicacion (publicacion_id, url, orden, es_reverso) VALUES
                    ('20000000-0000-0000-0000-000000000001', 'https://cdn.cardzone.hn/p1-reverso.webp', 2, true),
                    ('20000000-0000-0000-0000-000000000001', 'https://cdn.cardzone.hn/p1-frente.webp', 1, false);
                """);
        }
    }
}
