using Application.Features.Alertas.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>
/// HU-03.4: alertas activas que coinciden con una publicación. SQL directo porque los filtros viven en jsonb y el
/// texto usa la misma búsqueda de texto completo que el buscador (cardzone.es_sin_acentos sobre busqueda_vector).
/// La condición que cuenta es la verificada si existe; si no, la declarada.
/// </summary>
public class AlertasCoincidentesReadRepository : IAlertasCoincidentesReadRepository
{
    private readonly AppDbContext _dbContext;

    public AlertasCoincidentesReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Guid>> ListarUsuariosAsync(Guid publicacionId, CancellationToken cancellationToken = default) =>
        await _dbContext.Database.SqlQuery<Guid>($"""
            SELECT DISTINCT a.usuario_id AS "Value"
            FROM alerta_busqueda a
            JOIN publicacion p ON p.id = {publicacionId}
            JOIN categoria c ON c.id = p.categoria_id
            WHERE a.activa
              AND p.eliminado_en IS NULL
              AND a.usuario_id <> p.vendedor_id
              AND (a.texto IS NULL
                   OR p.busqueda_vector @@ websearch_to_tsquery('cardzone.es_sin_acentos', a.texto))
              AND (a.precio_maximo IS NULL
                   OR (p.precio IS NOT NULL AND p.precio <= a.precio_maximo))
              AND (a.filtros ->> 'categoria' IS NULL
                   OR a.filtros ->> 'categoria' = c.codigo)
              AND (jsonb_typeof(a.filtros -> 'condicion') IS DISTINCT FROM 'array'
                   OR jsonb_array_length(a.filtros -> 'condicion') = 0
                   OR a.filtros -> 'condicion' @> to_jsonb(coalesce(p.condicion_verificada, p.condicion_declarada)))
              AND (a.filtros ->> 'ciudad' IS NULL
                   OR lower(a.filtros ->> 'ciudad') = lower(p.ciudad))
            """).ToListAsync(cancellationToken);
}
