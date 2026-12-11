using Application.Common.DTOs;
using Application.Features.Busqueda.DTOs;
using Application.Features.Busqueda.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Core.Entities;
using Infrastructure.Identity;
using Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;

namespace Infrastructure.Persistence.Repositories;

/// <summary>
/// Arma la consulta de búsqueda agregando solo los filtros presentes (todos con AND).
/// </summary>
public class BusquedaPublicacionesReadRepository : IBusquedaPublicacionesReadRepository
{
    private const string ConfiguracionTexto = "cardzone.es_sin_acentos";

    private readonly AppDbContext _dbContext;

    public BusquedaPublicacionesReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>Publicación con su vendedor; con inicializador de miembros para que EF lo traduzca.</summary>
    private sealed class Fila
    {
        public required Publicacion P { get; init; }
        public required ApplicationUser U { get; init; }
    }

    public async Task<PaginadoResponse<ResultadoBusquedaDto>> BuscarAsync(
        BuscarPublicacionesQuery query,
        CancellationToken cancellationToken = default)
    {
        var filas = Filtrar(query);

        var total = await filas.CountAsync(cancellationToken);

        var items = await Ordenar(filas, query)
            .Skip((query.Pagina - 1) * query.Tamano)
            .Take(query.Tamano)
            .Select(f => new ResultadoBusquedaDto(
                f.P.Id,
                f.P.Titulo,
                f.P.Precio,
                f.P.Modalidad,
                f.P.CondicionDeclarada,
                f.P.CondicionVerificada,
                f.P.Ciudad,
                f.P.Fotos
                    .OrderBy(foto => foto.Orden)
                    .Select(foto => foto.Url)
                    .FirstOrDefault(),
                f.P.CreadoEn,
                new VendedorBusquedaDto(
                    f.U.Id,
                    f.U.NombreUsuario,
                    f.U.PromedioVendedor,
                    f.U.IdentidadVerificada)))
            .ToListAsync(cancellationToken);

        return new PaginadoResponse<ResultadoBusquedaDto>(items, query.Pagina, query.Tamano, total);
    }

    private IQueryable<Fila> Filtrar(BuscarPublicacionesQuery query)
    {
        var visibles = EstadosPublicacion.Visibles.ToList();

        var publicaciones = _dbContext.Publicaciones
            .AsNoTracking()
            .Where(p => p.EliminadoEn == null && visibles.Contains(p.Estado));

        if (query.Q is { } texto)
        {
            publicaciones = publicaciones.Where(p => EF.Property<NpgsqlTsVector>(p, PublicacionConfiguration.BusquedaVector)
                .Matches(EF.Functions.WebSearchToTsQuery(ConfiguracionTexto, texto)));
        }

        if (query.Categoria is { } categoria)
            publicaciones = publicaciones.Where(p => p.CategoriaId == categoria);

        if (query.Juego is { } juego)
            publicaciones = publicaciones.Where(p => p.DetalleTcg != null && p.DetalleTcg.JuegoId == juego);

        if (query.Plataforma is { } plataforma)
            publicaciones = publicaciones.Where(p => p.DetalleVideojuego != null && p.DetalleVideojuego.PlataformaId == plataforma);

        if (query.Condicion is { } condicion)
            publicaciones = publicaciones.Where(p => (p.CondicionVerificada ?? p.CondicionDeclarada) == condicion);

        if (query.PrecioMin is { } precioMin)
            publicaciones = publicaciones.Where(p => p.Precio != null && p.Precio >= precioMin);

        if (query.PrecioMax is { } precioMax)
            publicaciones = publicaciones.Where(p => p.Precio != null && p.Precio <= precioMax);

        if (query.Ciudad is { } ciudad)
            publicaciones = publicaciones.Where(p => p.Ciudad.ToLower() == ciudad);

        if (query.SoloVerificados)
            publicaciones = publicaciones.Where(p => p.CondicionVerificada != null);

        return publicaciones.Join(
            _dbContext.Users,
            p => p.VendedorId,
            u => u.Id,
            (p, u) => new Fila { P = p, U = u });
    }

    /// <summary>
    /// Cada orden desempata por Id para que la paginación sea estable.
    /// </summary>
    private static IQueryable<Fila> Ordenar(IQueryable<Fila> filas, BuscarPublicacionesQuery query)
    {
        var orden = query.Orden == OrdenBusqueda.Relevancia && query.Q is null
            ? OrdenBusqueda.Fecha
            : query.Orden;

        return orden switch
        {
            OrdenBusqueda.Relevancia when query.Q is { } texto => filas
                .OrderByDescending(f => EF.Property<NpgsqlTsVector>(f.P, PublicacionConfiguration.BusquedaVector)
                    .Rank(EF.Functions.WebSearchToTsQuery(ConfiguracionTexto, texto)))
                .ThenByDescending(f => f.P.CreadoEn)
                .ThenBy(f => f.P.Id),

            OrdenBusqueda.PrecioAsc => filas
                .OrderBy(f => f.P.Precio == null)
                .ThenBy(f => f.P.Precio)
                .ThenBy(f => f.P.Id),

            OrdenBusqueda.PrecioDesc => filas
                .OrderBy(f => f.P.Precio == null)
                .ThenByDescending(f => f.P.Precio)
                .ThenBy(f => f.P.Id),

            OrdenBusqueda.Reputacion => filas
                .OrderBy(f => f.U.PromedioVendedor == null)
                .ThenByDescending(f => f.U.PromedioVendedor)
                .ThenByDescending(f => f.U.VentasCompletadas)
                .ThenBy(f => f.P.Id),

            _ => filas
                .OrderByDescending(f => f.P.CreadoEn)
                .ThenBy(f => f.P.Id)
        };
    }
}
