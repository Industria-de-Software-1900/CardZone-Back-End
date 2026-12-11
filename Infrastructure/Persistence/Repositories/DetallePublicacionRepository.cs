using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class DetallePublicacionRepository : IDetallePublicacionRepository
{
    private readonly AppDbContext _dbContext;

    public DetallePublicacionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DetallePublicacionDto?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var fila = await _dbContext.Publicaciones
            .AsNoTracking()
            .Where(p => p.Id == id && p.EliminadoEn == null)
            .Select(p => new
            {
                Publicacion = p,
                Categoria = _dbContext.Categorias.Where(c => c.Id == p.CategoriaId).FirstOrDefault(),
                Fotos = p.Fotos.OrderBy(f => f.Orden).Select(f => new FotoDetalleDto(f.Id, f.Url, f.Orden, f.EsReverso)).ToList(),
                Tcg = p.DetalleTcg == null ? null : new DetalleTcgDto(
                    p.DetalleTcg.JuegoId,
                    _dbContext.Juegos.Where(j => j.Id == p.DetalleTcg.JuegoId).Select(j => j.Nombre).FirstOrDefault() ?? string.Empty,
                    p.DetalleTcg.SetEdicion,
                    p.DetalleTcg.NumeroCarta,
                    p.DetalleTcg.Idioma,
                    p.DetalleTcg.Graduada),
                Videojuego = p.DetalleVideojuego == null ? null : new DetalleVideojuegoDto(
                    p.DetalleVideojuego.PlataformaId,
                    _dbContext.Plataformas.Where(x => x.Id == p.DetalleVideojuego.PlataformaId).Select(x => x.Nombre).FirstOrDefault() ?? string.Empty,
                    p.DetalleVideojuego.Region,
                    p.DetalleVideojuego.ContenidoCaja),
                Vendedor = _dbContext.Users
                    .Where(u => u.Id == p.VendedorId)
                    .Select(u => new VendedorResumenDto(u.Id, u.NombreUsuario, u.FotoUrl, u.PromedioVendedor, u.VentasCompletadas))
                    .First()
            })
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);

        if (fila is null)
            return null;

        var p = fila.Publicacion;
        var categoria = fila.Categoria;

        return new DetallePublicacionDto(
            p.Id,
            p.Titulo,
            p.Descripcion,
            p.Estado,
            new CategoriaPublicacionDto(
                p.CategoriaId,
                categoria?.Codigo ?? string.Empty,
                categoria?.Nombre ?? string.Empty,
                p.TipoCondicion),
            p.CondicionDeclarada,
            p.CondicionVerificada,
            p.Precio,
            p.Modalidad,
            p.MetodosPago,
            p.TipoEntrega,
            p.CostoEnvio,
            p.Ciudad,
            p.Vistas,
            p.CreadoEn,
            p.ActualizadoEn,
            fila.Fotos,
            fila.Tcg,
            fila.Videojuego,
            fila.Vendedor);
    }

    public async Task<CriterioSimilaresDto?> ObtenerCriterioSimilaresAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Publicaciones
            .AsNoTracking()
            .Where(p => p.Id == id && p.EliminadoEn == null)
            .Select(p => new CriterioSimilaresDto(
                p.Id,
                p.VendedorId,
                p.Estado,
                p.DetalleTcg == null ? (short?)null : p.DetalleTcg.JuegoId,
                p.DetalleVideojuego == null ? (short?)null : p.DetalleVideojuego.PlataformaId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PublicacionSimilarDto>> ListarSimilaresAsync(
        CriterioSimilaresDto criterio, int maximo, CancellationToken cancellationToken = default)
    {
        var juegoId = criterio.JuegoId;
        var plataformaId = criterio.PlataformaId;

        return await _dbContext.Publicaciones
            .AsNoTracking()
            .Where(p => p.Id != criterio.Id
                     && p.EliminadoEn == null
                     && p.Estado == EstadosPublicacion.Activa
                     && ((juegoId != null && p.DetalleTcg != null && p.DetalleTcg.JuegoId == juegoId)
                         || (plataformaId != null && p.DetalleVideojuego != null && p.DetalleVideojuego.PlataformaId == plataformaId)))
            .OrderByDescending(p => p.CreadoEn)
            .ThenBy(p => p.Id)
            .Take(maximo)
            .Select(p => new PublicacionSimilarDto(
                p.Id,
                p.Titulo,
                p.Precio,
                p.Modalidad,
                p.CondicionDeclarada,
                p.CondicionVerificada,
                p.Ciudad,
                p.Fotos.OrderBy(f => f.Orden).Select(f => f.Url).FirstOrDefault(),
                p.CreadoEn))
            .ToListAsync(cancellationToken);
    }

    public async Task RegistrarVistaAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _dbContext.Publicaciones
            .Where(p => p.Id == id && p.EliminadoEn == null)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Vistas, p => p.Vistas + 1), cancellationToken);
    }
}
