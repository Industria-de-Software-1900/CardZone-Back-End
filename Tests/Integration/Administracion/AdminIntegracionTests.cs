using System.Net;
using Application.Common.Interfaces;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Services;
using Core.Constants;
using FluentAssertions;
using Infrastructure.Auditoria;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Integration.Administracion;

/// <summary>
/// HU-15.1 contra Postgres real: consultas con roles y joins, auditoría jsonb/inet leída de vuelta y
/// confirmación de un destacado (transacción + destacado en un guardado).
/// </summary>
public class AdminIntegracionTests : IClassFixture<AdminIntegracionTests.DatosAdminFixture>
{
    private static readonly Guid SuperAdmin = Guid.Parse("15100000-0000-0000-0000-000000000001");
    private static readonly Guid Admin = Guid.Parse("15100000-0000-0000-0000-000000000002");
    private static readonly Guid Vendedor = Guid.Parse("15100000-0000-0000-0000-000000000003");
    private static readonly Guid Transaccion = Guid.Parse("15100000-0000-0000-0000-0000000000d1");
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly DatosAdminFixture _fixture;

    public AdminIntegracionTests(DatosAdminFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ListarUsuarios_PorRol_DevuelveSusRolesOrdenados()
    {
        // Arrange
        await using var db = _fixture.CrearDbContext();
        var repo = new UsuariosAdminReadRepository(db);

        // Act
        var admins = await repo.ListarAsync(new FiltroUsuariosAdmin { Rol = RolesUsuario.SuperAdministrador });
        var porTexto = await repo.ListarAsync(new FiltroUsuariosAdmin { Texto = "VENDE" });

        // Assert
        admins.Total.Should().Be(1);
        admins.Items[0].Id.Should().Be(SuperAdmin);
        admins.Items[0].Roles.Should().Equal(RolesUsuario.Administrador, RolesUsuario.SuperAdministrador);
        porTexto.Items.Should().ContainSingle(u => u.Id == Vendedor);
    }

    [Fact]
    public async Task ListarTransacciones_PorConcepto_IncluyeNombreDeQuienPaga()
    {
        // Arrange
        await using var db = _fixture.CrearDbContext();

        // Act
        var pagina = await new TransaccionesAdminReadRepository(db)
            .ListarAsync(new FiltroTransaccionesAdmin { Concepto = EstadosTransaccion.ConceptoDestacado, UsuarioId = Vendedor });

        // Assert
        pagina.Items.Should().ContainSingle(t => t.Id == Transaccion).Which.Usuario.Should().Be("vendedor151");
    }

    [Fact]
    public async Task ConfirmarDestacado_YAuditar_QuedaActivoYLaAuditoriaSeLeeComoJson()
    {
        // Arrange
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(Admin);
        currentUser.Setup(c => c.DireccionIp).Returns(IPAddress.Parse("190.5.10.20"));
        var tiempo = new FakeTimeProvider(Ahora);

        // Act
        await using (var db = _fixture.CrearDbContext())
        {
            var contexto = new ContextoAuditoriaAdmin();
            await new ConfirmarTransaccionDestacado(new DestacadoWriteRepository(db), contexto, currentUser.Object, db, tiempo)
                .EjecutarAsync(Transaccion);

            // Lo que hace FiltroAccionesAuditadas al terminar la acción.
            new RegistroAuditoriaAdmin(db, currentUser.Object, tiempo).Registrar(
                "ConfirmarDestacado", "transaccion", contexto.Detalle!.EntidadId!, contexto.Detalle.Antes, contexto.Detalle.Despues);
            await db.SaveChangesAsync();
        }

        // Assert
        await using var lectura = _fixture.CrearDbContext();
        var destacado = await lectura.Destacados.AsNoTracking().SingleAsync(d => d.TransaccionId == Transaccion);
        destacado.Estado.Should().Be(EstadosDestacado.Activo);
        destacado.Fin.Should().Be(Ahora.AddDays(7));

        var auditoria = await new AuditoriaAdminReadRepository(lectura)
            .ListarAsync(new FiltroAuditoriaAdmin { AdminId = Admin, Desde = Ahora.AddMinutes(-1) });
        var accion = auditoria.Items.Should().ContainSingle().Subject;
        accion.Admin.Should().Be("admin151");
        accion.Ip.Should().Be("190.5.10.20");
        accion.Despues!.Value.GetProperty("estado").GetString().Should().Be(EstadosTransaccion.Confirmada);
    }

    public class DatosAdminFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync("""
                INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email) VALUES
                    ('15100000-0000-0000-0000-000000000001', 'super151', 'Tegucigalpa', 's151@cz.hn', 'S151@CZ.HN'),
                    ('15100000-0000-0000-0000-000000000002', 'admin151', 'Tegucigalpa', 'a151@cz.hn', 'A151@CZ.HN'),
                    ('15100000-0000-0000-0000-000000000003', 'vendedor151', 'Tegucigalpa', 'v151@cz.hn', 'V151@CZ.HN');

                INSERT INTO usuario_rol (usuario_id, rol_id)
                SELECT u.id, r.id FROM (VALUES
                    ('15100000-0000-0000-0000-000000000001'::uuid, 'SUPER_ADMINISTRADOR'),
                    ('15100000-0000-0000-0000-000000000001'::uuid, 'ADMINISTRADOR'),
                    ('15100000-0000-0000-0000-000000000002'::uuid, 'ADMINISTRADOR'),
                    ('15100000-0000-0000-0000-000000000003'::uuid, 'VENDEDOR')) AS u(id, rol)
                JOIN rol r ON r.normalized_name = u.rol;

                INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                         precio, modalidad, ciudad)
                SELECT '15100000-0000-0000-0000-0000000000b1', '15100000-0000-0000-0000-000000000003', c.id,
                       g.tipo, 'Carta destacada', g.codigo, 100, 'Venta', 'Tegucigalpa'
                FROM categoria c, guia_condicion g WHERE g.tipo = 'Carta' LIMIT 1;

                INSERT INTO transaccion (id, usuario_id, concepto, monto, metodo, estado, comprobante_url) VALUES
                    ('15100000-0000-0000-0000-0000000000d1', '15100000-0000-0000-0000-000000000003', 'Destacado', 1.00,
                     'Transferencia', 'ComprobanteEnviado', 'https://placehold.co/comprobante.png');

                INSERT INTO destacado (publicacion_id, paquete_id, transaccion_id)
                SELECT '15100000-0000-0000-0000-0000000000b1', pd.id, '15100000-0000-0000-0000-0000000000d1'
                FROM paquete_destacado pd WHERE pd.dias = 7;
                """);
        }
    }
}
