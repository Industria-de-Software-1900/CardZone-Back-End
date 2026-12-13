using System.Net;
using Application.Common.Interfaces;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using Application.Features.Administracion.Services;
using Application.Features.Administracion.Validators;
using FluentAssertions;
using Infrastructure.Auditoria;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Integration.Administracion;

/// <summary>HU-15.5 contra Postgres real: precio vigente vs. futuro, guardado con auditoría (jsonb, inet).</summary>
public class PreciosIntegracionTests : IClassFixture<PreciosIntegracionTests.DatosPreciosFixture>
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 11, 15, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset InicioFuturo = new(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid AdminId = Guid.Parse("a0000000-0000-0000-0000-000000000001");

    private readonly DatosPreciosFixture _fixture;

    public PreciosIntegracionTests(DatosPreciosFixture fixture)
    {
        _fixture = fixture;
    }

    // ---------- Precio vigente y precio futuro ----------

    [Fact]
    public async Task ObtenerVigenteAsync_ConPrecioFuturo_DevuelveElActualYLaFechaDelProximoCambio()
    {
        await using var dbContext = _fixture.CrearDbContext();
        var repository = new ConfiguracionPrecioRepository(dbContext);

        var vigente = await repository.ObtenerVigenteAsync("destacado.3d", Ahora);

        vigente.Should().Be(new PrecioVigente(
            "destacado.3d", 1.00m, "HNL", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), InicioFuturo));
    }

    [Fact]
    public async Task ObtenerVigenteAsync_CuandoLlegaLaFechaDelFuturo_DevuelveElNuevo()
    {
        await using var dbContext = _fixture.CrearDbContext();
        var repository = new ConfiguracionPrecioRepository(dbContext);

        var vigente = await repository.ObtenerVigenteAsync("destacado.3d", InicioFuturo);

        vigente!.Monto.Should().Be(45.00m);
        vigente.ProximoCambio.Should().BeNull();
    }

    [Fact]
    public async Task ObtenerVigenteAsync_ClaveInexistente_DevuelveNull()
    {
        await using var dbContext = _fixture.CrearDbContext();

        (await new ConfiguracionPrecioRepository(dbContext).ObtenerVigenteAsync("no.existe", Ahora)).Should().BeNull();
    }

    [Fact]
    public async Task ListarAsync_DevuelveElSeedYElProgramado()
    {
        await using var dbContext = _fixture.CrearDbContext();

        var registros = await new ConfiguracionPrecioRepository(dbContext).ListarAsync();

        registros.Select(r => r.Clave).Should().Contain(["destacado.3d", "destacado.7d", "destacado.15d", "plan.pro.mensual"]);
        registros.Where(r => r.Clave == "destacado.3d").Select(r => r.Monto).Should().Equal(45.00m, 1.00m);
    }

    // ---------- Guardado + auditoría ----------

    [Fact]
    public async Task ActualizarPrecio_GuardaElPrecioYLaAuditoriaYElProveedorLeeElNuevoValor()
    {
        var tiempo = new FakeTimeProvider(Ahora);
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(AdminId);
        currentUser.Setup(c => c.DireccionIp).Returns(IPAddress.Parse("190.5.10.20"));

        await using (var dbContext = _fixture.CrearDbContext())
        {
            var contexto = new ContextoAuditoriaAdmin();
            var useCase = new ActualizarPrecio(
                new ConfiguracionPrecioRepository(dbContext),
                contexto,
                Mock.Of<IInvalidadorCachePrecios>(),
                dbContext,
                currentUser.Object,
                new ActualizarPrecioRequestValidator(tiempo),
                tiempo);

            await useCase.EjecutarAsync("destacado.15d", new ActualizarPrecioRequest(120.50m, null));

            // Lo que hace FiltroAuditoriaAdmin al terminar la acción.
            new RegistroAuditoriaAdmin(dbContext, currentUser.Object, tiempo).Registrar(
                ActualizarPrecio.AccionAuditoria, ActualizarPrecio.EntidadAuditoria,
                contexto.Detalle!.EntidadId!, contexto.Detalle.Antes, contexto.Detalle.Despues);
            await dbContext.SaveChangesAsync();
        }

        await using var verificacion = _fixture.CrearDbContext();
        var precio = await new ProveedorPrecios(new ConfiguracionPrecioRepository(verificacion), tiempo)
            .ObtenerPrecioVigenteAsync("destacado.15d");
        precio.Monto.Should().Be(120.50m);

        var auditoria = await verificacion.AccionesAdmin.AsNoTracking().SingleAsync(a => a.EntidadId == "destacado.15d");
        auditoria.AdminId.Should().Be(AdminId);
        auditoria.Accion.Should().Be("ActualizarPrecio");
        auditoria.Entidad.Should().Be("configuracion_precio");
        auditoria.Ip.Should().Be(IPAddress.Parse("190.5.10.20"));
        auditoria.Antes.Should().Contain("\"monto\": 1.00");
        auditoria.Despues.Should().Contain("\"monto\": 120.50");
    }

    /// <summary>Precios del seed (1.00 desde 2026-01-01) más un precio futuro de destacado.3d y un admin.</summary>
    public class DatosPreciosFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync("""
                INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email) VALUES
                    ('a0000000-0000-0000-0000-000000000001', 'admin', 'Tegucigalpa', 'admin@cardzone.hn', 'ADMIN@CARDZONE.HN');

                INSERT INTO configuracion_precio (clave, monto, vigente_desde, creado_por) VALUES
                    ('destacado.3d', 45.00, '2026-12-20T00:00:00Z', 'a0000000-0000-0000-0000-000000000001');
                """);
        }
    }
}
