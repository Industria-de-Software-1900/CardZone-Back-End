using Application.Features.Deseos.DTOs;
using FluentAssertions;
using Infrastructure.Persistence.Repositories;

namespace CardZone.Tests.Integration.Alertas;

/// <summary>
/// HU-03.4 contra Postgres real: coincidencia de alertas (texto sin acentos, filtros jsonb, precio, ciudad,
/// condición verificada) y lista de deseos (orden, disponibilidad, eliminadas fuera).
/// </summary>
public class AlertasYDeseosIntegracionTests : IClassFixture<AlertasYDeseosIntegracionTests.DatosFixture>
{
    private static Guid U(int n) => Guid.Parse($"10000000-0000-0000-0000-{n:D12}");
    private static Guid P(int n) => Guid.Parse($"20000000-0000-0000-0000-{n:D12}");
    private static readonly Guid Vendedor = U(99);

    private readonly DatosFixture _fixture;

    public AlertasYDeseosIntegracionTests(DatosFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<IReadOnlyList<Guid>> Coincidencias(Guid publicacionId)
    {
        await using var db = _fixture.CrearDbContext();
        return await new AlertasCoincidentesReadRepository(db).ListarUsuariosAsync(publicacionId);
    }

    [Fact]
    public async Task ListarUsuarios_Charizard_DevuelveSoloLasAlertasQueCoincidenSinRepetirNiIncluirAlVendedor()
    {
        var usuarios = await Coincidencias(P(1));

        // U1: texto + categoría + condición + precio (y una segunda alerta: no se repite)
        // U2: "pokemon" sin acento coincide con "Pokémon" · U8: ciudad sin importar mayúsculas
        usuarios.Should().BeEquivalentTo([U(1), U(2), U(8)]);
    }

    [Fact]
    public async Task ListarUsuarios_CondicionVerificada_CuentaSobreLaDeclarada()
    {
        // P2 declara LP pero el verificador asignó NM: la alerta de U6 (solo NM) coincide.
        var usuarios = await Coincidencias(P(2));

        usuarios.Should().Contain(U(6));
    }

    [Fact]
    public async Task ListarUsuarios_TradeSinPrecio_NoCoincideConAlertasConPrecioMaximo()
    {
        var usuarios = await Coincidencias(P(4));

        usuarios.Should().NotContain(U(1)).And.NotContain(U(4));
        usuarios.Should().Contain(U(2)); // solo texto: sí coincide
    }

    [Fact]
    public async Task Deseos_Listar_OmiteEliminadasYMarcaLasNoDisponibles()
    {
        await using var db = _fixture.CrearDbContext();

        var pagina = await new ListaDeseosReadRepository(db).ListarAsync(U(1), new ListarDeseosQuery());

        pagina.Total.Should().Be(2);
        pagina.Items.Select(d => d.PublicacionId).Should().Equal(P(2), P(1)); // más reciente primero
        pagina.Items[0].Disponible.Should().BeFalse();
        pagina.Items[0].Estado.Should().Be("Pausada");
        pagina.Items[1].Disponible.Should().BeTrue();
        pagina.Items[1].FotoUrl.Should().Be("https://cdn.cardzone.hn/p1-frente.webp");
    }

    [Fact]
    public async Task Deseos_Repositorio_PublicacionEliminadaNoEsVigente()
    {
        await using var db = _fixture.CrearDbContext();
        var repo = new ListaDeseosRepository(db);

        (await repo.ObtenerVendedorPublicacionVigenteAsync(P(1))).Should().Be(Vendedor);
        (await repo.ObtenerVendedorPublicacionVigenteAsync(P(3))).Should().BeNull();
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
                FROM (SELECT generate_series(1, 9) AS i UNION ALL SELECT 99) s;

                INSERT INTO publicacion (id, vendedor_id, categoria_id, tipo_condicion, titulo, descripcion,
                                         condicion_declarada, condicion_verificada, precio, modalidad, ciudad, estado, eliminado_en)
                SELECT v.id::uuid, '10000000-0000-0000-0000-000000000099', c.id, 'Carta', v.titulo, v.descripcion,
                       v.declarada, v.verificada, v.precio, v.modalidad, 'Tegucigalpa', v.estado, v.eliminado::timestamptz
                FROM (VALUES
                    ('20000000-0000-0000-0000-000000000001', 'Charizard Holo Base Set', 'Pokémon clásico de 1999', 'LP', NULL, 2500.00, 'Venta', 'Activa', NULL),
                    ('20000000-0000-0000-0000-000000000002', 'Blastoise Base Set', 'Pokémon clásico', 'LP', 'NM', 1500.00, 'Venta', 'Pausada', NULL),
                    ('20000000-0000-0000-0000-000000000003', 'Venusaur Base Set', 'Pokémon clásico', 'LP', NULL, 1200.00, 'Venta', 'Activa', '2026-12-01T00:00:00Z'),
                    ('20000000-0000-0000-0000-000000000004', 'Charizard para cambio', 'Pokémon, solo trade', 'LP', NULL, NULL, 'Trade', 'Activa', NULL)
                ) AS v(id, titulo, descripcion, declarada, verificada, precio, modalidad, estado, eliminado)
                JOIN categoria c ON c.codigo = 'cartas-tcg';

                INSERT INTO foto_publicacion (publicacion_id, url, orden, es_reverso) VALUES
                    ('20000000-0000-0000-0000-000000000001', 'https://cdn.cardzone.hn/p1-reverso.webp', 2, true),
                    ('20000000-0000-0000-0000-000000000001', 'https://cdn.cardzone.hn/p1-frente.webp', 1, false);

                INSERT INTO alerta_busqueda (usuario_id, texto, filtros, precio_maximo, activa) VALUES
                    ('10000000-0000-0000-0000-000000000001', 'charizard', '{"categoria": "cartas-tcg", "condicion": ["NM", "LP"]}', 3000.00, true),
                    ('10000000-0000-0000-0000-000000000001', 'base set', '{}', NULL, true),
                    ('10000000-0000-0000-0000-000000000002', 'pokemon', '{}', NULL, true),
                    ('10000000-0000-0000-0000-000000000003', 'zelda', '{}', NULL, true),
                    ('10000000-0000-0000-0000-000000000004', NULL, '{"categoria": "cartas-tcg"}', 2000.00, true),
                    ('10000000-0000-0000-0000-000000000005', NULL, '{"categoria": "videojuegos"}', NULL, true),
                    ('10000000-0000-0000-0000-000000000006', NULL, '{"categoria": "cartas-tcg", "condicion": ["NM"]}', NULL, true),
                    ('10000000-0000-0000-0000-000000000007', NULL, '{"ciudad": "San Pedro Sula"}', NULL, true),
                    ('10000000-0000-0000-0000-000000000008', 'charizard', '{"ciudad": "TEGUCIGALPA"}', NULL, true),
                    ('10000000-0000-0000-0000-000000000009', 'charizard', '{}', NULL, false),
                    ('10000000-0000-0000-0000-000000000099', 'charizard', '{}', NULL, true);

                INSERT INTO lista_deseos (usuario_id, publicacion_id, creado_en) VALUES
                    ('10000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001', '2026-12-01T10:00:00Z'),
                    ('10000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000002', '2026-12-02T10:00:00Z'),
                    ('10000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000003', '2026-12-03T10:00:00Z');
                """);
        }
    }
}
