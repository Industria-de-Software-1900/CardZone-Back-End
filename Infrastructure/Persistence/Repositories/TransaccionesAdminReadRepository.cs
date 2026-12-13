using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class TransaccionesAdminReadRepository : ITransaccionesAdminReadRepository
{
    private readonly AppDbContext _dbContext;

    public TransaccionesAdminReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaginadoResponse<TransaccionAdminDto>> ListarAsync(
        FiltroTransaccionesAdmin filtro, CancellationToken cancellationToken = default)
    {
        var transacciones = _dbContext.Transacciones.AsNoTracking();

        if (filtro.Concepto is not null)
            transacciones = transacciones.Where(t => t.Concepto == filtro.Concepto);
        if (filtro.Estado is not null)
            transacciones = transacciones.Where(t => t.Estado == filtro.Estado);
        if (filtro.UsuarioId.HasValue)
            transacciones = transacciones.Where(t => t.UsuarioId == filtro.UsuarioId.Value);
        if (filtro.Desde.HasValue)
            transacciones = transacciones.Where(t => t.CreadaEn >= filtro.Desde.Value);
        if (filtro.Hasta.HasValue)
            transacciones = transacciones.Where(t => t.CreadaEn < filtro.Hasta.Value);

        var (items, total) = await transacciones
            .Join(_dbContext.Users, t => t.UsuarioId, u => u.Id, (t, u) => new { t, Usuario = u.NombreUsuario })
            .OrderByDescending(x => x.t.CreadaEn)
            .ThenBy(x => x.t.Id)
            .Select(x => new TransaccionAdminDto(
                x.t.Id, x.t.UsuarioId, x.Usuario, x.t.PedidoId, x.t.Concepto, x.t.Monto, x.t.Metodo, x.t.Estado,
                x.t.ComprobanteUrl, x.t.CreadaEn, x.t.ConfirmadaEn, x.t.ConfirmadaPor))
            .PaginarAsync(filtro, cancellationToken);

        return new PaginadoResponse<TransaccionAdminDto>(items, filtro.Pagina, filtro.TamanoPagina, total);
    }
}
