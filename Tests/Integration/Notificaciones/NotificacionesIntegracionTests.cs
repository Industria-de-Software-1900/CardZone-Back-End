using Application.Features.Notificaciones.DTOs;
using Core.Constants;
using Core.Entities;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CardZone.Tests.Integration.Notificaciones;

/// <summary>
/// HU-14.1 contra Postgres real: bandeja paginada y filtrada, contador, marcar todas (ExecuteUpdate),
/// preferencias con clave compuesta y datos del destinatario. Cada test usa su propio usuario.
/// </summary>
public class NotificacionesIntegracionTests : IClassFixture<NotificacionesIntegracionTests.DatosNotificacionesFixture>
{
    private static readonly Guid UsuarioBandeja = Usuario(1);
    private static readonly Guid UsuarioLeerTodas = Usuario(2);
    private static readonly Guid UsuarioPreferencias = Usuario(3);
    private static readonly Guid OtroUsuario = Usuario(4);
    private static readonly DateTimeOffset Base = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly DatosNotificacionesFixture _fixture;

    public NotificacionesIntegracionTests(DatosNotificacionesFixture fixture)
    {
        _fixture = fixture;
    }

    private static Guid Usuario(int n) => Guid.Parse($"12000000-0000-0000-0000-{n:D12}");

    private async Task SembrarAsync(Guid usuarioId, int cantidad, int leidas)
    {
        await using var db = _fixture.CrearDbContext();
        var repo = new NotificacionWriteRepository(db);
        for (var i = 0; i < cantidad; i++)
        {
            var notificacion = Notificacion.Crear(usuarioId, TiposNotificacion.MensajeNuevo, $"Aviso {i}", "texto",
                $"/conversaciones/{i}", Base.AddMinutes(i));
            if (i < leidas)
                notificacion.MarcarLeida(Base.AddDays(1));
            repo.Agregar(notificacion);
        }
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Listar_PaginadoMasRecientesPrimeroYSoloDelUsuario()
    {
        // Arrange: 5 del usuario (2 leídas); el fixture ya tiene 1 no leída de otro usuario.
        await SembrarAsync(UsuarioBandeja, 5, leidas: 2);
        await using var db = _fixture.CrearDbContext();
        var repo = new NotificacionReadRepository(db);

        // Act
        var pagina1 = await repo.ListarAsync(UsuarioBandeja, new ListarNotificacionesQuery { Pagina = 1, TamanoPagina = 2 });
        var pagina3 = await repo.ListarAsync(UsuarioBandeja, new ListarNotificacionesQuery { Pagina = 3, TamanoPagina = 2 });
        var noLeidas = await repo.ListarAsync(UsuarioBandeja, new ListarNotificacionesQuery { SoloNoLeidas = true });
        var contador = await repo.ContarNoLeidasAsync(UsuarioBandeja);

        // Assert
        pagina1.Total.Should().Be(5);
        pagina1.Items.Select(n => n.Titulo).Should().Equal("Aviso 4", "Aviso 3");
        pagina1.Items[0].Enlace.Should().Be("/conversaciones/4");
        pagina3.Items.Select(n => n.Titulo).Should().Equal("Aviso 0");
        pagina3.Items[0].LeidaEn.Should().NotBeNull();
        noLeidas.Total.Should().Be(3);
        noLeidas.Items.Should().OnlyContain(n => n.LeidaEn == null);
        contador.Should().Be(3);
    }

    [Fact]
    public async Task MarcarTodasLeidas_SoloLasNoLeidasDelUsuario()
    {
        // Arrange
        await SembrarAsync(UsuarioLeerTodas, 4, leidas: 1);
        var ahora = Base.AddDays(3);

        // Act
        int actualizadas;
        await using (var db = _fixture.CrearDbContext())
            actualizadas = await new NotificacionWriteRepository(db).MarcarTodasLeidasAsync(UsuarioLeerTodas, ahora);

        // Assert
        actualizadas.Should().Be(3);
        await using var lectura = _fixture.CrearDbContext();
        var notificaciones = await lectura.Notificaciones.AsNoTracking()
            .Where(n => n.UsuarioId == UsuarioLeerTodas).ToListAsync();
        notificaciones.Should().OnlyContain(n => n.LeidaEn != null);
        notificaciones.Count(n => n.LeidaEn == ahora).Should().Be(3); // la ya leída conserva su fecha
        (await new NotificacionReadRepository(lectura).ContarNoLeidasAsync(OtroUsuario)).Should().Be(1);
    }

    [Fact]
    public async Task Preferencias_GuardarYCambiar_SeLeenPorTipoYCanal()
    {
        // Arrange: desactiva Correo y Push de AlertaBusqueda.
        await using (var db = _fixture.CrearDbContext())
        {
            var repo = new PreferenciaNotificacionWriteRepository(db);
            repo.Agregar(PreferenciaNotificacion.Crear(UsuarioPreferencias, TiposNotificacion.AlertaBusqueda, CanalesNotificacion.Correo, false));
            repo.Agregar(PreferenciaNotificacion.Crear(UsuarioPreferencias, TiposNotificacion.AlertaBusqueda, CanalesNotificacion.Push, false));
            await db.SaveChangesAsync();
        }

        // Act: reactiva Push con la fila existente.
        await using (var db = _fixture.CrearDbContext())
        {
            var existentes = await new PreferenciaNotificacionWriteRepository(db).ObtenerDelUsuarioAsync(UsuarioPreferencias);
            existentes.Single(p => p.Canal == CanalesNotificacion.Push).CambiarActiva(true);
            await db.SaveChangesAsync();
        }

        // Assert
        await using var lectura = _fixture.CrearDbContext();
        var repoLectura = new PreferenciaNotificacionReadRepository(lectura);
        (await repoLectura.ListarCanalesDesactivadosAsync(UsuarioPreferencias, TiposNotificacion.AlertaBusqueda))
            .Should().Equal(CanalesNotificacion.Correo);
        (await repoLectura.ListarCanalesDesactivadosAsync(UsuarioPreferencias, TiposNotificacion.MensajeNuevo))
            .Should().BeEmpty();
        (await repoLectura.ListarAsync(UsuarioPreferencias)).Should().BeEquivalentTo(new[]
        {
            new PreferenciaGuardada(TiposNotificacion.AlertaBusqueda, CanalesNotificacion.Correo, false),
            new PreferenciaGuardada(TiposNotificacion.AlertaBusqueda, CanalesNotificacion.Push, true)
        });
    }

    [Fact]
    public async Task ObtenerDestinatario_DevuelveNombreYCorreo_ONullSiNoExiste()
    {
        // Arrange
        await using var db = _fixture.CrearDbContext();
        var repo = new NotificacionReadRepository(db);

        // Act
        var destinatario = await repo.ObtenerDestinatarioAsync(UsuarioBandeja);
        var inexistente = await repo.ObtenerDestinatarioAsync(Guid.NewGuid());

        // Assert
        destinatario.Should().Be(new DestinatarioNotificacion("bandeja", "b@cz.hn"));
        inexistente.Should().BeNull();
    }

    public class DatosNotificacionesFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync("""
                INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email) VALUES
                    ('12000000-0000-0000-0000-000000000001', 'bandeja', 'Tegucigalpa', 'b@cz.hn', 'B@CZ.HN'),
                    ('12000000-0000-0000-0000-000000000002', 'leertodas', 'Tegucigalpa', 'l@cz.hn', 'L@CZ.HN'),
                    ('12000000-0000-0000-0000-000000000003', 'preferencias', 'Tegucigalpa', 'p@cz.hn', 'P@CZ.HN'),
                    ('12000000-0000-0000-0000-000000000004', 'otro', 'Tegucigalpa', 'o@cz.hn', 'O@CZ.HN');

                INSERT INTO notificacion (usuario_id, tipo, titulo, texto) VALUES
                    ('12000000-0000-0000-0000-000000000004', 'MensajeNuevo', 'Aviso ajeno', 'texto');
                """);
        }
    }
}
