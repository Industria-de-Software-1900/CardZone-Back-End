using Application.Features.Resenas.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Core.Rules;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Identity;

public class ResumenCalificacionesService : IResumenCalificacionesService
{
    private readonly AppDbContext _dbContext;

    public ResumenCalificacionesService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task RecalcularAsync(Guid usuarioId, string rol, CancellationToken cancellationToken = default)
    {
        var totales = await _dbContext.Resenas
            .Where(r => r.CalificadoId == usuarioId && r.RolCalificado == rol)
            .GroupBy(_ => 1)
            .Select(g => new { Suma = g.Sum(r => (int)r.Estrellas), Cantidad = g.Count() })
            .FirstOrDefaultAsync(cancellationToken);

        var promedioRedondeado = totales is null
            ? (decimal?)null
            : CalculoCalificaciones.Promedio(totales.Suma, totales.Cantidad);

        var usuarios = _dbContext.Users.Where(u => u.Id == usuarioId);

        if (rol == RolesResena.Vendedor)
        {
            var ventas = await _dbContext.Pedidos
                .CountAsync(p => p.VendedorId == usuarioId && p.Estado == EstadosPedido.Completado, cancellationToken);

            await usuarios.ExecuteUpdateAsync(s => s
                .SetProperty(u => u.PromedioVendedor, promedioRedondeado)
                .SetProperty(u => u.VentasCompletadas, ventas), cancellationToken);
        }
        else
        {
            await usuarios.ExecuteUpdateAsync(s => s
                .SetProperty(u => u.PromedioComprador, promedioRedondeado), cancellationToken);
        }
    }
}
