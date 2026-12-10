using Application.Features.Catalogos.DTOs;
using Application.Features.Catalogos.Interfaces;
using Application.Features.Publicaciones.Validators;
using Core.Constants;
using Core.Enums;
using Moq;

namespace CardZone.Tests.Application.Publicaciones;

/// <summary>Catálogos con la forma de 02_seed_base.sql para los tests de validadores.</summary>
internal static class CatalogosDePrueba
{
    public const short CategoriaCartas = 1;
    public const short CategoriaVideojuegos = 2;
    public const short CategoriaConsolas = 3;
    public const short CategoriaOtros = 4;

    public const short JuegoPokemon = 1;
    public const short JuegoInactivoOInexistente = 99;

    public const short PlataformaSnes = 2;
    public const short PlataformaInactivaOInexistente = 99;

    public static CatalogosPublicacionResponse Crear() => new(
        Categorias:
        [
            new CategoriaDto(CategoriaCartas, "cartas-tcg", "Cartas TCG", nameof(TipoCategoria.Carta), 1),
            new CategoriaDto(CategoriaVideojuegos, "videojuegos", "Videojuegos", nameof(TipoCategoria.Videojuego), 2),
            new CategoriaDto(CategoriaConsolas, "consolas", "Consolas y accesorios", nameof(TipoCategoria.Videojuego), 3),
            new CategoriaDto(CategoriaOtros, "otros", "Otros coleccionables", nameof(TipoCategoria.Otro), 4)
        ],
        Juegos:
        [
            new ItemCatalogoDto(JuegoPokemon, "Pokémon"),
            new ItemCatalogoDto(2, "Magic: The Gathering")
        ],
        Plataformas:
        [
            new ItemCatalogoDto(1, "NES"),
            new ItemCatalogoDto(PlataformaSnes, "SNES")
        ],
        Idiomas: IdiomasCarta.Todos,
        Regiones: RegionesVideojuego.Todas,
        GuiaCondiciones: new Dictionary<string, IReadOnlyList<CondicionDto>>
        {
            [nameof(TipoCategoria.Carta)] =
            [
                new CondicionDto(nameof(TipoCategoria.Carta), "NM", "Near Mint", "Como nueva.", null, 1),
                new CondicionDto(nameof(TipoCategoria.Carta), "LP", "Lightly Played", "Desgaste leve.", null, 2)
            ],
            [nameof(TipoCategoria.Videojuego)] =
            [
                new CondicionDto(nameof(TipoCategoria.Videojuego), "SELLADO", "Nuevo sellado", "Sellado de fábrica.", null, 1),
                new CondicionDto(nameof(TipoCategoria.Videojuego), "CIB", "Completo en caja (CIB)", "Juego, caja y manual.", null, 2)
            ]
        });

    public static Mock<IObtenerCatalogosPublicacion> CrearMock()
    {
        var mock = new Mock<IObtenerCatalogosPublicacion>();
        mock.Setup(c => c.EjecutarAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Crear());
        return mock;
    }

    /// <summary>Validador real de los datos comunes de crear y editar, sobre estos catálogos.</summary>
    public static DatosPublicacionValidator DatosPublicacionValidator(IObtenerCatalogosPublicacion catalogos) =>
        new(new DatosCategoriaRequestValidator(
            catalogos,
            new DetalleTcgValidator(catalogos),
            new DetalleVideojuegoValidator(catalogos)));
}
