using System.Diagnostics;
using Application.Features.Explorar.Services;
using CardZone.Contracts.Explorar;
using CardZone.Tests.Application.Publicaciones;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;

namespace CardZone.Tests.Integration.Explorar;

/// <summary>
/// HU-03.1 contra Postgres real. Los 1 000 anuncios masivos son más antiguos que los de prueba,
/// así que no alteran los 10 más recientes de cada sección.
/// </summary>
public class ExplorarIntegracionTests : IClassFixture<ExplorarIntegracionTests.DatosExplorarFixture>
{
    private readonly DatosExplorarFixture _fixture;

    public ExplorarIntegracionTests(DatosExplorarFixture fixture)
    {
        _fixture = fixture;
    }

    private static Guid Id(int n) => Guid.Parse($"00000000-0000-0000-0000-{n:D12}");

    private async Task<ExplorarResponse> ObtenerAsync()
    {
        await using var dbContext = _fixture.CrearDbContext();
        var useCase = new ObtenerExplorar(CatalogosDePrueba.CrearMock().Object, new ExplorarReadRepository(dbContext));
        return await useCase.EjecutarAsync();
    }

    private static SeccionExplorarDto Seccion(ExplorarResponse portada, string clave) =>
        portada.Secciones.Single(s => s.Clave == clave);

    // CA1

    [Fact]
    public async Task Obtener_CartasConDoceActivas_DevuelveLasDiezMasRecientes()
    {
        var cartas = Seccion(await ObtenerAsync(), "cartas");

        cartas.Publicaciones.Select(p => p.Id).Should().Equal(Enumerable.Range(1, 10).Select(n => Id(13 - n)));
    }

    [Fact]
    public async Task Obtener_Videojuegos_IncluyeConsolasYCompletaDiezConLasMasAntiguas()
    {
        var videojuegos = Seccion(await ObtenerAsync(), "videojuegos");

        videojuegos.Publicaciones.Should().HaveCount(10);
        videojuegos.Publicaciones.Take(3).Select(p => p.Id).Should().Equal(Id(23), Id(22), Id(21));
        videojuegos.Publicaciones.Should().OnlyContain(p => p.Condicion == "CIB" || p.Condicion == "SIN_MANUAL");
    }

    [Fact]
    public async Task Obtener_Recientes_MezclaCategoriasPorFecha()
    {
        var recientes = Seccion(await ObtenerAsync(), "recientes");

        recientes.Publicaciones.Select(p => p.Id).Should().Equal(
            Id(23), Id(22), Id(21), Id(12), Id(11), Id(10), Id(9), Id(8), Id(7), Id(6));
    }

    // CA2

    [Fact]
    public async Task Obtener_NuncaDevuelveNoActivas()
    {
        var portada = await ObtenerAsync();

        var ids = portada.Secciones.SelectMany(s => s.Publicaciones).Select(p => p.Id).ToList();
        ids.Should().NotContain([Id(31), Id(32), Id(33), Id(34), Id(35)]);
    }

    // CA3

    [Fact]
    public async Task Obtener_Tarjeta_TraePrimeraFotoCondicionVerificadaYDatos()
    {
        var cartas = Seccion(await ObtenerAsync(), "cartas");

        cartas.Publicaciones.Single(p => p.Id == Id(12)).Should().BeEquivalentTo(new
        {
            Id = Id(12),
            Titulo = "Carta 12",
            Precio = 120.00m,
            Modalidad = "Venta",
            FotoUrl = "https://cdn.cardzone.hn/p/12-frente.webp",
            Condicion = "LP",
            Ciudad = "Tegucigalpa",
            Verificada = true
        });
        cartas.Publicaciones.Single(p => p.Id == Id(11)).Should().BeEquivalentTo(new
        {
            FotoUrl = (string?)null,
            Condicion = "NM",
            Verificada = false
        });
    }

    [Fact]
    public async Task Obtener_TradeSinPrecio_TraeModalidadYPrecioNull()
    {
        var videojuegos = Seccion(await ObtenerAsync(), "videojuegos");

        videojuegos.Publicaciones.Single(p => p.Id == Id(23))
            .Should().BeEquivalentTo(new { Precio = (decimal?)null, Modalidad = "Trade" });
    }

    // CA4

    [Fact]
    public async Task Obtener_ConMilPublicaciones_RespondeEnMenosDe500Ms()
    {
        await ObtenerAsync(); // calentamiento: conexión, pool y plan de EF

        var tiempos = new List<long>();
        for (var i = 0; i < 5; i++)
        {
            var reloj = Stopwatch.StartNew();
            await ObtenerAsync();
            tiempos.Add(reloj.ElapsedMilliseconds);
        }

        tiempos.Should().OnlyContain(ms => ms < 500, $"tiempos medidos: {string.Join(", ", tiempos)} ms");
    }

    /// <summary>
    /// Ids 1-12 cartas activas, 21-23 videojuegos/consolas activos, 31-35 no activas (más recientes que todo),
    /// y 1 000 anuncios masivos antiguos con 2 fotos cada uno.
    /// </summary>
    public class DatosExplorarFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync(DatosDePrueba);
        }

        private const string DatosDePrueba = """
            INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email) VALUES
                ('10000000-0000-0000-0000-000000000001', 'vendedor', 'Tegucigalpa', 'v@cardzone.hn', 'V@CARDZONE.HN');

            -- 1 000 anuncios masivos (enero 2026): 80 % activos, mitad cartas y mitad videojuegos/consolas
            INSERT INTO publicacion (vendedor_id, categoria_id, tipo_condicion, titulo, descripcion,
                                     condicion_declarada, precio, modalidad, ciudad, estado, creado_en)
            SELECT '10000000-0000-0000-0000-000000000001',
                   CASE WHEN i % 2 = 0 THEN 1 ELSE 2 + (i % 4 = 1)::int END,
                   CASE WHEN i % 2 = 0 THEN 'Carta' ELSE 'Videojuego' END,
                   'Masivo ' || i, 'Descripción del anuncio masivo ' || i,
                   CASE WHEN i % 2 = 0 THEN 'NM' ELSE 'CIB' END,
                   10 + i, 'Venta', 'Tegucigalpa',
                   CASE i % 10 WHEN 0 THEN 'Pausada' WHEN 5 THEN 'Vendida' ELSE 'Activa' END,
                   TIMESTAMPTZ '2026-01-01T00:00:00Z' + i * INTERVAL '1 minute'
            FROM generate_series(1, 1000) AS i;

            INSERT INTO foto_publicacion (publicacion_id, url, orden, es_reverso)
            SELECT p.id, 'https://cdn.cardzone.hn/p/' || p.id || '-' || o || '.webp', o, o = 2
            FROM publicacion p CROSS JOIN generate_series(1, 2) AS o
            WHERE p.titulo LIKE 'Masivo %';

            -- Cartas activas 1..12 (noviembre), la 12 es la más reciente
            INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                     condicion_verificada, precio, modalidad, ciudad, estado, creado_en)
            SELECT ('00000000-0000-0000-0000-' || lpad(i::text, 12, '0'))::uuid,
                   '10000000-0000-0000-0000-000000000001', 1, 'Carta', 'Carta ' || i, 'NM',
                   CASE WHEN i = 12 THEN 'LP' END, i * 10, 'Venta', 'Tegucigalpa', 'Activa',
                   TIMESTAMPTZ '2026-11-01T00:00:00Z' + i * INTERVAL '1 hour'
            FROM generate_series(1, 12) AS i;

            INSERT INTO foto_publicacion (publicacion_id, url, orden, es_reverso) VALUES
                ('00000000-0000-0000-0000-000000000012', 'https://cdn.cardzone.hn/p/12-reverso.webp', 2, true),
                ('00000000-0000-0000-0000-000000000012', 'https://cdn.cardzone.hn/p/12-frente.webp', 1, false);

            -- Videojuegos y consolas activos, más recientes que las cartas
            INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                     condicion_verificada, precio, modalidad, ciudad, estado, creado_en) VALUES
                ('00000000-0000-0000-0000-000000000021', '10000000-0000-0000-0000-000000000001', 2, 'Videojuego', 'Mario 64', 'CIB', NULL, 900, 'Venta', 'Tegucigalpa', 'Activa', '2026-11-20T00:00:00Z'),
                ('00000000-0000-0000-0000-000000000022', '10000000-0000-0000-0000-000000000001', 3, 'Videojuego', 'Consola SNES', 'CIB', 'SIN_MANUAL', 2500, 'Venta', 'Tegucigalpa', 'Activa', '2026-11-21T00:00:00Z'),
                ('00000000-0000-0000-0000-000000000023', '10000000-0000-0000-0000-000000000001', 2, 'Videojuego', 'Zelda solo trade', 'CIB', NULL, NULL, 'Trade', 'Tegucigalpa', 'Activa', '2026-11-22T00:00:00Z');

            -- No activas, las más recientes de todas: si el filtro fallara, aparecerían primero
            INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, condicion_declarada,
                                     precio, modalidad, ciudad, estado, creado_en, eliminado_en) VALUES
                ('00000000-0000-0000-0000-000000000031', '10000000-0000-0000-0000-000000000001', 1, 'Carta', 'Pausada', 'NM', 10, 'Venta', 'Tegucigalpa', 'Pausada', '2026-12-01T00:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000032', '10000000-0000-0000-0000-000000000001', 1, 'Carta', 'Vendida', 'NM', 10, 'Venta', 'Tegucigalpa', 'Vendida', '2026-12-02T00:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000033', '10000000-0000-0000-0000-000000000001', 2, 'Videojuego', 'Oculta', 'CIB', 10, 'Venta', 'Tegucigalpa', 'Oculta', '2026-12-03T00:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000034', '10000000-0000-0000-0000-000000000001', 2, 'Videojuego', 'En negociación', 'CIB', 10, 'Venta', 'Tegucigalpa', 'EnNegociacion', '2026-12-04T00:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000035', '10000000-0000-0000-0000-000000000001', 1, 'Carta', 'Eliminada', 'NM', 10, 'Venta', 'Tegucigalpa', 'Activa', '2026-12-05T00:00:00Z', '2026-12-06T00:00:00Z');

            ANALYZE publicacion;
            ANALYZE foto_publicacion;
            """;
    }
}
