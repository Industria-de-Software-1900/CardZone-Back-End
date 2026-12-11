using Application.Features.Publicaciones.DTOs;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CardZone.Tests.Integration.Publicaciones;

/// <summary>HU-03.3 contra Postgres real: detalle completo, filtro de similares y conteo atómico de vistas.</summary>
public class DetallePublicacionRepositoryTests : IClassFixture<DetallePublicacionRepositoryTests.DatosDetalleFixture>
{
    private const short Pokemon = 1;
    private const short Snes = 2;

    private readonly DatosDetalleFixture _fixture;

    public DetallePublicacionRepositoryTests(DatosDetalleFixture fixture)
    {
        _fixture = fixture;
    }

    private static Guid Id(int n) => Guid.Parse($"00000000-0000-0000-0000-{n:D12}");

    private static readonly Guid VendedorId = Guid.Parse("10000000-0000-0000-0000-000000000001");

    // ---------- CA1 ----------

    [Fact]
    public async Task ObtenerDetalleAsync_Carta_TraeFotosCategoriaCondicionesPagosEntregaYVendedor()
    {
        await using var dbContext = _fixture.CrearDbContext();
        var repository = new DetallePublicacionRepository(dbContext);

        var detalle = await repository.ObtenerDetalleAsync(Id(1));

        detalle.Should().NotBeNull();
        detalle!.Should().BeEquivalentTo(new
        {
            Titulo = "Charizard origen",
            Estado = "Activa",
            Categoria = new CategoriaPublicacionDto(1, "cartas-tcg", "Cartas TCG", "Carta"),
            CondicionDeclarada = "NM",
            CondicionVerificada = "LP",
            Precio = 1500.00m,
            Modalidad = "VentaTrade",
            MetodosPago = new[] { "Efectivo", "Transferencia" },
            TipoEntrega = new[] { "EnPersona", "Encomienda" },
            CostoEnvio = 80.00m,
            Ciudad = "Tegucigalpa",
            DetalleTcg = new DetalleTcgDto(Pokemon, "Pokémon", "Base Set", "4/102", "Inglés", true),
            DetalleVideojuego = (DetalleVideojuegoDto?)null,
            Vendedor = new VendedorResumenDto(VendedorId, "ash", "https://cdn.cardzone.hn/u/ash.webp", 4.50m, 12)
        });
        detalle.Fotos.Select(f => (f.Orden, f.Url, f.EsReverso)).Should().Equal(
            (1, "https://cdn.cardzone.hn/p/1-frente.webp", false),
            (2, "https://cdn.cardzone.hn/p/1-reverso.webp", true));
    }

    [Fact]
    public async Task ObtenerDetalleAsync_Videojuego_TraeSuDetalleConPlataforma()
    {
        await using var dbContext = _fixture.CrearDbContext();
        var repository = new DetallePublicacionRepository(dbContext);

        var detalle = await repository.ObtenerDetalleAsync(Id(21));

        detalle!.DetalleTcg.Should().BeNull();
        detalle.DetalleVideojuego.Should().Be(new DetalleVideojuegoDto(Snes, "SNES", "NTSC-U", "Caja y manual"));
        detalle.Categoria.Tipo.Should().Be("Videojuego");
    }

    // ---------- CA2 ----------

    [Theory]
    [InlineData(11)] // eliminada
    [InlineData(99)] // inexistente
    public async Task ObtenerDetalleAsync_EliminadaOInexistente_DevuelveNull(int n)
    {
        await using var dbContext = _fixture.CrearDbContext();
        var repository = new DetallePublicacionRepository(dbContext);

        (await repository.ObtenerDetalleAsync(Id(n))).Should().BeNull();
        (await repository.ObtenerCriterioSimilaresAsync(Id(n))).Should().BeNull();
    }

    [Fact]
    public async Task ObtenerDetalleAsync_Pausada_LaDevuelveConSuEstadoParaQueDecidaElCasoDeUso()
    {
        await using var dbContext = _fixture.CrearDbContext();
        var repository = new DetallePublicacionRepository(dbContext);

        var detalle = await repository.ObtenerDetalleAsync(Id(10));

        detalle!.Estado.Should().Be("Pausada");
    }

    // ---------- CA3 ----------

    [Fact]
    public async Task ListarSimilaresAsync_MismoJuego_DevuelveLasSeisActivasMasRecientesSinLaPropia()
    {
        await using var dbContext = _fixture.CrearDbContext();
        var repository = new DetallePublicacionRepository(dbContext);
        var criterio = await repository.ObtenerCriterioSimilaresAsync(Id(1));

        var similares = await repository.ListarSimilaresAsync(criterio!, 6);

        criterio.Should().Be(new CriterioSimilaresDto(Id(1), VendedorId, "Activa", Pokemon, null));
        // 2..9 son Pokémon activas (9 la más reciente); 10 pausada, 11 eliminada, 12 en negociación y 13 de Magic quedan fuera.
        similares.Select(s => s.Id).Should().Equal(Id(9), Id(8), Id(7), Id(6), Id(5), Id(4));
        similares.Single(s => s.Id == Id(9)).FotoPortadaUrl.Should().Be("https://cdn.cardzone.hn/p/9-frente.webp");
    }

    [Fact]
    public async Task ListarSimilaresAsync_MismaPlataforma_SoloDevuelveEsaPlataforma()
    {
        await using var dbContext = _fixture.CrearDbContext();
        var repository = new DetallePublicacionRepository(dbContext);
        var criterio = await repository.ObtenerCriterioSimilaresAsync(Id(21));

        var similares = await repository.ListarSimilaresAsync(criterio!, 6);

        criterio!.PlataformaId.Should().Be(Snes);
        similares.Select(s => s.Id).Should().Equal(Id(22));
    }

    // ---------- CA4 ----------

    [Fact]
    public async Task RegistrarVistaAsync_DosVeces_IncrementaLaColumnaEnDos()
    {
        await using (var dbContext = _fixture.CrearDbContext())
        {
            var repository = new DetallePublicacionRepository(dbContext);
            await repository.RegistrarVistaAsync(Id(30));
            await repository.RegistrarVistaAsync(Id(30));
        }

        await using var verificacion = _fixture.CrearDbContext();
        var vistas = await verificacion.Publicaciones.Where(p => p.Id == Id(30)).Select(p => p.Vistas).SingleAsync();
        vistas.Should().Be(7);
    }

    [Fact]
    public async Task RegistrarVistaAsync_Eliminada_NoLaModifica()
    {
        await using (var dbContext = _fixture.CrearDbContext())
            await new DetallePublicacionRepository(dbContext).RegistrarVistaAsync(Id(11));

        await using var verificacion = _fixture.CrearDbContext();
        var vistas = await verificacion.Publicaciones.Where(p => p.Id == Id(11)).Select(p => p.Vistas).SingleAsync();
        vistas.Should().Be(3);
    }

    /// <summary>
    /// 1: carta Pokémon de origen con fotos y detalle. 2..9: Pokémon activas (más reciente = 9).
    /// 10 pausada, 11 eliminada, 12 en negociación (todas Pokémon y más recientes), 13 Magic activa.
    /// 21: videojuego SNES de origen, 22 SNES activa, 23 NES activa. 30: solo para contar vistas.
    /// </summary>
    public class DatosDetalleFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync(DatosDePrueba);
        }

        private const string DatosDePrueba = """
            INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email, foto_url, promedio_vendedor, ventas_completadas) VALUES
                ('10000000-0000-0000-0000-000000000001', 'ash', 'Tegucigalpa', 'ash@cardzone.hn', 'ASH@CARDZONE.HN',
                 'https://cdn.cardzone.hn/u/ash.webp', 4.50, 12);

            INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, descripcion, condicion_declarada,
                                     condicion_verificada, precio, modalidad, metodos_pago, tipo_entrega, costo_envio,
                                     ciudad, estado, vistas, creado_en) VALUES
                ('00000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', 1, 'Carta', 'Charizard origen',
                 'Holo', 'NM', 'LP', 1500, 'VentaTrade', '{Efectivo,Transferencia}', '{EnPersona,Encomienda}', 80,
                 'Tegucigalpa', 'Activa', 5, '2026-10-01T00:00:00Z');

            INSERT INTO detalle_tcg (publicacion_id, juego_id, set_edicion, numero_carta, idioma, graduada) VALUES
                ('00000000-0000-0000-0000-000000000001', 1, 'Base Set', '4/102', 'Inglés', true);

            INSERT INTO foto_publicacion (publicacion_id, url, orden, es_reverso) VALUES
                ('00000000-0000-0000-0000-000000000001', 'https://cdn.cardzone.hn/p/1-reverso.webp', 2, true),
                ('00000000-0000-0000-0000-000000000001', 'https://cdn.cardzone.hn/p/1-frente.webp', 1, false);

            -- 2..13: cartas; 10 pausada, 11 eliminada, 12 en negociación, 13 de Magic
            INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                     precio, modalidad, ciudad, estado, vistas, creado_en, eliminado_en)
            SELECT ('00000000-0000-0000-0000-' || lpad(i::text, 12, '0'))::uuid,
                   '10000000-0000-0000-0000-000000000001', 1, 'Carta', 'Carta ' || i, 'NM', 100 + i, 'Venta', 'Tegucigalpa',
                   CASE i WHEN 10 THEN 'Pausada' WHEN 12 THEN 'EnNegociacion' ELSE 'Activa' END,
                   CASE i WHEN 11 THEN 3 ELSE 0 END,
                   TIMESTAMPTZ '2026-11-01T00:00:00Z' + i * INTERVAL '1 hour',
                   CASE WHEN i = 11 THEN TIMESTAMPTZ '2026-12-01T00:00:00Z' END
            FROM generate_series(2, 13) AS i;

            INSERT INTO detalle_tcg (publicacion_id, juego_id, set_edicion, idioma)
            SELECT ('00000000-0000-0000-0000-' || lpad(i::text, 12, '0'))::uuid,
                   CASE WHEN i = 13 THEN 2 ELSE 1 END, 'Set ' || i, 'Español'
            FROM generate_series(2, 13) AS i;

            INSERT INTO foto_publicacion (publicacion_id, url, orden, es_reverso) VALUES
                ('00000000-0000-0000-0000-000000000009', 'https://cdn.cardzone.hn/p/9-reverso.webp', 2, true),
                ('00000000-0000-0000-0000-000000000009', 'https://cdn.cardzone.hn/p/9-frente.webp', 1, false);

            -- Videojuegos: 21 y 22 SNES, 23 NES. 30 solo para vistas.
            INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                     precio, modalidad, ciudad, estado, vistas, creado_en) VALUES
                ('00000000-0000-0000-0000-000000000021', '10000000-0000-0000-0000-000000000001', 2, 'Videojuego', 'Zelda SNES', 'CIB', 900, 'Venta', 'Tegucigalpa', 'Activa', 0, '2026-11-20T00:00:00Z'),
                ('00000000-0000-0000-0000-000000000022', '10000000-0000-0000-0000-000000000001', 2, 'Videojuego', 'Mario SNES', 'CIB', 700, 'Venta', 'Tegucigalpa', 'Activa', 0, '2026-11-21T00:00:00Z'),
                ('00000000-0000-0000-0000-000000000023', '10000000-0000-0000-0000-000000000001', 2, 'Videojuego', 'Mario NES', 'CIB', 500, 'Venta', 'Tegucigalpa', 'Activa', 0, '2026-11-22T00:00:00Z'),
                ('00000000-0000-0000-0000-000000000030', '10000000-0000-0000-0000-000000000001', 2, 'Videojuego', 'Contador', 'CIB', 100, 'Venta', 'Tegucigalpa', 'Activa', 5, '2026-11-23T00:00:00Z');

            INSERT INTO detalle_videojuego (publicacion_id, plataforma_id, region, contenido_caja) VALUES
                ('00000000-0000-0000-0000-000000000021', 2, 'NTSC-U', 'Caja y manual'),
                ('00000000-0000-0000-0000-000000000022', 2, 'PAL', NULL),
                ('00000000-0000-0000-0000-000000000023', 1, 'NTSC-U', NULL),
                ('00000000-0000-0000-0000-000000000030', 1, 'Libre', NULL);
            """;
    }
}
