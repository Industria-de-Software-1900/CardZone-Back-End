using Application.Common.DTOs;
using Application.Features.Resenas.DTOs;
using Application.Features.Resenas.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class ResenaRepository : IResenaRepository
{
    private readonly AppDbContext _dbContext;

    public ResenaRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Pedido?> ObtenerPedidoAsync(Guid pedidoId, CancellationToken cancellationToken = default) =>
        _dbContext.Pedidos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == pedidoId, cancellationToken);

    public Task<bool> ExisteAsync(Guid pedidoId, Guid autorId, CancellationToken cancellationToken = default) =>
        _dbContext.Resenas.AnyAsync(r => r.PedidoId == pedidoId && r.AutorId == autorId, cancellationToken);

    public void Agregar(Resena resena) => _dbContext.Resenas.Add(resena);

    public Task<bool> ExisteUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        _dbContext.Users.AnyAsync(u => u.Id == usuarioId, cancellationToken);

    public async Task<PaginadoResponse<ResenaDto>> ListarRecibidasAsync(
        Guid usuarioId, ResenasQuery query, CancellationToken cancellationToken = default)
    {
        var resenas = _dbContext.Resenas
            .AsNoTracking()
            .Where(r => r.CalificadoId == usuarioId);

        if (query.Rol is not null)
            resenas = resenas.Where(r => r.RolCalificado == query.Rol);

        var total = await resenas.CountAsync(cancellationToken);

        var items = await resenas
            .OrderByDescending(r => r.CreadoEn)
            .ThenBy(r => r.Id)
            .Skip((query.Pagina - 1) * query.TamanoPagina)
            .Take(query.TamanoPagina)
            .Select(r => new ResenaDto(
                r.Id,
                r.PedidoId,
                r.Estrellas,
                r.Comentario,
                r.RolCalificado,
                r.CreadoEn,
                _dbContext.Users
                    .Where(u => u.Id == r.AutorId)
                    .Select(u => new AutorResenaDto(u.Id, u.NombreUsuario, u.FotoUrl))
                    .First()))
            .ToListAsync(cancellationToken);

        return new PaginadoResponse<ResenaDto>(items, query.Pagina, query.TamanoPagina, total);
    }
}
