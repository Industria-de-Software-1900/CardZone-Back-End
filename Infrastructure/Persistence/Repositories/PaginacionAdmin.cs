using Application.Features.Administracion.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>HU-15.1: cuenta y toma la página pedida de una consulta ya ordenada.</summary>
internal static class PaginacionAdmin
{
    public static async Task<(List<T> Items, int Total)> PaginarAsync<T>(
        this IQueryable<T> consultaOrdenada, FiltroPaginadoAdmin filtro, CancellationToken cancellationToken)
    {
        var total = await consultaOrdenada.CountAsync(cancellationToken);
        var items = await consultaOrdenada
            .Skip((filtro.Pagina - 1) * filtro.TamanoPagina)
            .Take(filtro.TamanoPagina)
            .ToListAsync(cancellationToken);
        return (items, total);
    }
}
