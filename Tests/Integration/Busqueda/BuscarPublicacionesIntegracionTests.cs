using Application.Common.DTOs;
using Application.Features.Busqueda.DTOs;
using Application.Features.Busqueda.Services;
using Application.Features.Busqueda.Validators;
using CardZone.Infrastructure.Persistence;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;

namespace CardZone.Tests.Integration.Busqueda;

/// <summary>
/// HU-03.2 contra Postgres real: tsvector es_sin_acentos, filtros AND, órdenes, paginación y estados visibles.
/// </summary>
public class BuscarPublicacionesIntegracionTests : IClassFixture<BuscarPublicacionesIntegracionTests.DatosBusquedaFixture>
{
    // Catálogos de 02_seed_base.sql
    private const short CategoriaCartas = 1;
    private const short CategoriaVideojuegos = 2;
    private const short JuegoPokemon = 1;
    private const short PlataformaSnes = 2;

    // Visibles (los Id crecen en el mismo orden para que el desempate sea predecible)
    private static readonly Guid Charizard = Id(1);      // Ana, Pokémon NM verificada NM, 3500, Tegucigalpa
    private static readonly Guid Pikachu = Id(2);        // Beto, Pokémon LP, 150, San Pedro Sula
    private static readonly Guid BlackLotus = Id(3);     // Carla, Magic HP, 90000, Tegucigalpa
    private static readonly Guid MarioWorld = Id(4);     // Beto, SNES CIB, 800, Tegucigalpa
    private static readonly Guid ZeldaTrade = Id(5);     // Ana, NES CIB verificada SIN_MANUAL, sin precio, Tegucigalpa
    private static readonly Guid LoteCartas = Id(6);     // Carla, Pokémon LP, 500, Comayagua; menciona charizard una vez

    // No visibles
    private static readonly Guid CharizardPausada = Id(11);
    private static readonly Guid CharizardVendida = Id(12);
    private static readonly Guid CharizardOculta = Id(13);
    private static readonly Guid CharizardEliminada = Id(14);
    private static readonly Guid CharizardReservada = Id(15); // HU-05.1: con pedido en curso sale de búsqueda

    private static readonly Guid[] Visibles = [Charizard, Pikachu, BlackLotus, MarioWorld, ZeldaTrade, LoteCartas];

    private readonly DatosBusquedaFixture _fixture;

    public BuscarPublicacionesIntegracionTests(DatosBusquedaFixture fixture)
    {
        _fixture = fixture;
    }

    private static Guid Id(int n) => Guid.Parse($"00000000-0000-0000-0000-{n:D12}");

    private async Task<IReadOnlyList<Guid>> BuscarIdsAsync(BuscarPublicacionesQuery query) =>
        (await BuscarAsync(query)).Items.Select(i => i.Id).ToList();

    private async Task<PaginadoResponse<ResultadoBusquedaDto>> BuscarAsync(BuscarPublicacionesQuery query)
    {
        await using var dbContext = _fixture.CrearDbContext();
        var useCase = new BuscarPublicaciones(
            new BuscarPublicacionesQueryValidator(),
            new BusquedaPublicacionesReadRepository(dbContext));
        return await useCase.EjecutarAsync(query with { Tamano = 50 });
    }

    // CA1: texto y cada filtro

    [Fact]
    public async Task Buscar_TextoSinAcentos_EncuentraTitulosConAcento()
    {
        var ids = await BuscarIdsAsync(new() { Q = "pokemon" });

        ids.Should().BeEquivalentTo([Charizard, Pikachu]);
    }

    [Fact]
    public async Task Buscar_Categoria_DevuelveSoloEsaCategoria()
    {
        var ids = await BuscarIdsAsync(new() { Categoria = CategoriaVideojuegos });

        ids.Should().BeEquivalentTo([MarioWorld, ZeldaTrade]);
    }

    [Fact]
    public async Task Buscar_Juego_FiltraPorDetalleTcg()
    {
        var ids = await BuscarIdsAsync(new() { Juego = JuegoPokemon });

        ids.Should().BeEquivalentTo([Charizard, Pikachu, LoteCartas]);
    }

    [Fact]
    public async Task Buscar_Plataforma_FiltraPorDetalleVideojuego()
    {
        var ids = await BuscarIdsAsync(new() { Plataforma = PlataformaSnes });

        ids.Should().Equal(MarioWorld);
    }

    [Fact]
    public async Task Buscar_Condicion_UsaLaVerificadaCuandoExiste()
    {
        (await BuscarIdsAsync(new() { Condicion = "CIB" })).Should().Equal(MarioWorld);
        (await BuscarIdsAsync(new() { Condicion = "SIN_MANUAL" })).Should().Equal(ZeldaTrade);
    }

    [Fact]
    public async Task Buscar_RangoDePrecio_IncluyeLimitesYExcluyeSinPrecio()
    {
        var ids = await BuscarIdsAsync(new() { PrecioMin = 150, PrecioMax = 800 });

        ids.Should().BeEquivalentTo([Pikachu, LoteCartas, MarioWorld]);
    }

    [Fact]
    public async Task Buscar_CiudadEnMayusculas_CoincideSinDistinguirMayusculas()
    {
        var ids = await BuscarIdsAsync(new() { Ciudad = "  TEGUCIGALPA " });

        ids.Should().BeEquivalentTo([Charizard, BlackLotus, MarioWorld, ZeldaTrade]);
    }

    [Fact]
    public async Task Buscar_SoloVerificados_DevuelveConCondicionVerificada()
    {
        var ids = await BuscarIdsAsync(new() { SoloVerificados = true });

        ids.Should().BeEquivalentTo([Charizard, ZeldaTrade]);
    }

    // CA2: AND

    [Fact]
    public async Task Buscar_TodosLosFiltros_CombinaConAnd()
    {
        var query = new BuscarPublicacionesQuery
        {
            Q = "charizard",
            Categoria = CategoriaCartas,
            Juego = JuegoPokemon,
            Condicion = "NM",
            PrecioMin = 1000,
            PrecioMax = 5000,
            Ciudad = "tegucigalpa",
            SoloVerificados = true
        };

        var resultado = await BuscarAsync(query);

        resultado.Total.Should().Be(1);
        resultado.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Id = Charizard,
            Titulo = "Charizard Holo Pokémon Base Set",
            Precio = 3500.00m,
            CondicionVerificada = "NM",
            Ciudad = "Tegucigalpa",
            FotoPrincipal = "https://cdn.cardzone.hn/p/charizard-frente.webp",
            Vendedor = new { NombreUsuario = "ana", PromedioVendedor = 4.80m, IdentidadVerificada = true }
        });
    }

    [Fact]
    public async Task Buscar_FiltrosQueNoCoincidenJuntos_NoDevuelveNada()
    {
        var resultado = await BuscarAsync(new() { Juego = JuegoPokemon, Ciudad = "Comayagua", SoloVerificados = true });

        resultado.Items.Should().BeEmpty();
        resultado.Total.Should().Be(0);
    }

    // CA3: órdenes

    [Fact]
    public async Task Buscar_OrdenRelevancia_PoneArribaLaMasRelevante()
    {
        var ids = await BuscarIdsAsync(new() { Q = "charizard", Orden = OrdenBusqueda.Relevancia });

        ids.Should().Equal(Charizard, LoteCartas);
    }

    [Fact]
    public async Task Buscar_OrdenPrecioAsc_SinPrecioAlFinal()
    {
        var ids = await BuscarIdsAsync(new() { Orden = OrdenBusqueda.PrecioAsc });

        ids.Should().Equal(Pikachu, LoteCartas, MarioWorld, Charizard, BlackLotus, ZeldaTrade);
    }

    [Fact]
    public async Task Buscar_OrdenPrecioDesc_SinPrecioAlFinal()
    {
        var ids = await BuscarIdsAsync(new() { Orden = OrdenBusqueda.PrecioDesc });

        ids.Should().Equal(BlackLotus, Charizard, MarioWorld, LoteCartas, Pikachu, ZeldaTrade);
    }

    [Theory]
    [InlineData(OrdenBusqueda.Fecha)]
    [InlineData(OrdenBusqueda.Relevancia)]
    public async Task Buscar_OrdenFechaOSinTexto_MasRecientesPrimero(string orden)
    {
        var ids = await BuscarIdsAsync(new() { Orden = orden });

        ids.Should().Equal(LoteCartas, ZeldaTrade, MarioWorld, BlackLotus, Pikachu, Charizard);
    }

    [Fact]
    public async Task Buscar_OrdenReputacion_PromedioDescSinCalificacionAlFinal()
    {
        var ids = await BuscarIdsAsync(new() { Orden = OrdenBusqueda.Reputacion });

        ids.Should().Equal(Charizard, ZeldaTrade, Pikachu, MarioWorld, BlackLotus, LoteCartas);
    }

    // CA4: paginación

    [Fact]
    public async Task Buscar_SegundaPagina_DevuelveTotalYLaPorcionCorrecta()
    {
        await using var dbContext = _fixture.CrearDbContext();
        var useCase = new BuscarPublicaciones(
            new BuscarPublicacionesQueryValidator(), new BusquedaPublicacionesReadRepository(dbContext));

        var resultado = await useCase.EjecutarAsync(new() { Orden = OrdenBusqueda.Fecha, Pagina = 2, Tamano = 2 });

        resultado.Total.Should().Be(6);
        resultado.Pagina.Should().Be(2);
        resultado.TamanoPagina.Should().Be(2);
        resultado.Items.Select(i => i.Id).Should().Equal(MarioWorld, BlackLotus);
    }

    // CA5: estados visibles

    [Fact]
    public async Task Buscar_SinFiltros_ExcluyePausadasVendidasOcultasYEliminadas()
    {
        var resultado = await BuscarAsync(new());

        resultado.Total.Should().Be(Visibles.Length);
        resultado.Items.Select(i => i.Id).Should().BeEquivalentTo(Visibles)
            .And.NotContain([CharizardPausada, CharizardVendida, CharizardOculta, CharizardEliminada]);
    }

    [Fact]
    public async Task Buscar_TextoQueSoloCoincideConNoVisibles_NoLasDevuelve()
    {
        var ids = await BuscarIdsAsync(new() { Q = "charizard" });

        ids.Should().NotContain([CharizardPausada, CharizardVendida, CharizardOculta, CharizardEliminada, CharizardReservada]);
    }

    /// <summary>Contenedor con esquema, catálogos y los anuncios de prueba.</summary>
    public class DatosBusquedaFixture : PostgresFixture
    {
        public override async Task InitializeAsync()
        {
            await base.InitializeAsync();
            await EjecutarSqlAsync(DatosDePrueba);
        }

        private const string DatosDePrueba = """
            INSERT INTO usuario (id, nombre_usuario, ciudad, email, normalized_email, promedio_vendedor, ventas_completadas, identidad_verificada) VALUES
                ('10000000-0000-0000-0000-000000000001', 'ana',   'Tegucigalpa',    'ana@cardzone.hn',   'ANA@CARDZONE.HN',   4.80, 10, true),
                ('10000000-0000-0000-0000-000000000002', 'beto',  'San Pedro Sula', 'beto@cardzone.hn',  'BETO@CARDZONE.HN',  3.50, 50, false),
                ('10000000-0000-0000-0000-000000000003', 'carla', 'Comayagua',      'carla@cardzone.hn', 'CARLA@CARDZONE.HN', NULL,   0, false);

            INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, descripcion,
                                     condicion_declarada, condicion_verificada, precio, modalidad, ciudad, estado, creado_en, eliminado_en) VALUES
                ('00000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', 1, 'Carta', 'Charizard Holo Pokémon Base Set', 'Charizard original, el charizard más buscado.', 'NM', 'NM', 3500, 'Venta', 'Tegucigalpa', 'Activa', '2026-11-01T10:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000002', 1, 'Carta', 'Pikachu Pokémon promo', NULL, 'LP', NULL, 150, 'Venta', 'San Pedro Sula', 'Activa', '2026-11-02T10:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000003', 1, 'Carta', 'Black Lotus Alpha', 'Magic clásico.', 'HP', NULL, 90000, 'Venta', 'Tegucigalpa', 'Activa', '2026-11-03T10:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000004', '10000000-0000-0000-0000-000000000002', 2, 'Videojuego', 'Super Mario World', NULL, 'CIB', NULL, 800, 'Venta', 'Tegucigalpa', 'Activa', '2026-11-04T10:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000005', '10000000-0000-0000-0000-000000000001', 2, 'Videojuego', 'Zelda solo intercambio', NULL, 'CIB', 'SIN_MANUAL', NULL, 'Trade', 'Tegucigalpa', 'Activa', '2026-11-05T10:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000006', '10000000-0000-0000-0000-000000000003', 1, 'Carta', 'Lote de cartas variadas', 'Incluye un charizard.', 'LP', NULL, 500, 'Venta', 'Comayagua', 'Activa', '2026-11-06T10:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000011', '10000000-0000-0000-0000-000000000001', 1, 'Carta', 'Charizard pausado', NULL, 'NM', 'NM', 1000, 'Venta', 'Tegucigalpa', 'Pausada', '2026-11-07T10:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000012', '10000000-0000-0000-0000-000000000001', 1, 'Carta', 'Charizard vendido', NULL, 'NM', 'NM', 1000, 'Venta', 'Tegucigalpa', 'Vendida', '2026-11-08T10:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000013', '10000000-0000-0000-0000-000000000001', 1, 'Carta', 'Charizard oculto', NULL, 'NM', 'NM', 1000, 'Venta', 'Tegucigalpa', 'Oculta', '2026-11-09T10:00:00Z', NULL),
                ('00000000-0000-0000-0000-000000000014', '10000000-0000-0000-0000-000000000001', 1, 'Carta', 'Charizard eliminado', NULL, 'NM', 'NM', 1000, 'Venta', 'Tegucigalpa', 'Activa', '2026-11-10T10:00:00Z', '2026-11-11T10:00:00Z'),
                ('00000000-0000-0000-0000-000000000015', '10000000-0000-0000-0000-000000000001', 1, 'Carta', 'Charizard reservado', NULL, 'NM', 'NM', 1000, 'Venta', 'Tegucigalpa', 'EnNegociacion', '2026-11-12T10:00:00Z', NULL);

            INSERT INTO detalle_tcg (publicacion_id, juego_id, set_edicion, idioma) VALUES
                ('00000000-0000-0000-0000-000000000001', 1, 'Base Set', 'Inglés'),
                ('00000000-0000-0000-0000-000000000002', 1, 'Promo', 'Español'),
                ('00000000-0000-0000-0000-000000000003', 2, 'Alpha', 'Inglés'),
                ('00000000-0000-0000-0000-000000000006', 1, 'Varios', 'Español'),
                ('00000000-0000-0000-0000-000000000011', 1, 'Base Set', 'Inglés'),
                ('00000000-0000-0000-0000-000000000012', 1, 'Base Set', 'Inglés'),
                ('00000000-0000-0000-0000-000000000013', 1, 'Base Set', 'Inglés'),
                ('00000000-0000-0000-0000-000000000014', 1, 'Base Set', 'Inglés'),
                ('00000000-0000-0000-0000-000000000015', 1, 'Base Set', 'Inglés');

            INSERT INTO detalle_videojuego (publicacion_id, plataforma_id, region) VALUES
                ('00000000-0000-0000-0000-000000000004', 2, 'NTSC-U'),
                ('00000000-0000-0000-0000-000000000005', 1, 'NTSC-U');

            INSERT INTO foto_publicacion (publicacion_id, url, orden, es_reverso) VALUES
                ('00000000-0000-0000-0000-000000000001', 'https://cdn.cardzone.hn/p/charizard-reverso.webp', 2, true),
                ('00000000-0000-0000-0000-000000000001', 'https://cdn.cardzone.hn/p/charizard-frente.webp', 1, false);
            """;
    }
}
